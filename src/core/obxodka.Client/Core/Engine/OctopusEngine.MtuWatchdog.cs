namespace obxodka.Core;

public sealed partial class OctopusEngine
{
    private int _isScanningMtu;
    private CancellationTokenSource? _mtuScanCts;
    private long _watchdogArmedTicks;

    //взвод сторожевого таймера контроля зависания трафика
    //включение фонового сторожевого контроля трафика и калибровки mtu
    public void ArmTrafficWatchdog()
    {
        Volatile.Write(ref _watchdogArmedTicks, Environment.TickCount64);
        Volatile.Write(ref _lastHealthyRxTicks, Stopwatch.GetTimestamp());
        if (_transport is ObxodkaWebSocketTransport or ObxodkaXhttpTransport or ObxodkaRealityTransport)
        {
            //на облачных edge-каналах не бьем пачками зондов сразу после хэндшейка чтобы не триггерить тспу/waf
            LockEdgeTransportMtu(_transport);
            return;
        }

        ScheduleSmartMtuScan(4000);
    }

    //фиксация безопасного mtu 1280 для облачных транспортов с синхронизацией ос и сервера
    private void LockEdgeTransportMtu(IVpnTransport? transport)
    {
        if (transport is null)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            const int targetMtu = SmartMtuEngine.DefaultMtu;
            try
            {
                SmartMtuEngine.CurrentMtu = targetMtu;
                EmitStatus(VpnStatusMessages.MtuSyncingWithServer(targetMtu));
                await transport.SendMtuSyncAsync(targetMtu).ConfigureAwait(false);
                OnMtuUpdated?.Invoke(targetMtu);
                EmitStatus(VpnStatusMessages.MtuLocked(targetMtu));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                AppLogger.LogWarning($"[SMART MTU] Edge MTU lock sync error: {ex.Message}");
            }
        });
    }

    //планирование отложенного интеллектуального замера mtu
    public void ScheduleSmartMtuScan(int delayMs = 2500)
    {
        var engineCts = _cts;
        if (engineCts is null || engineCts.IsCancellationRequested)
        {
            return;
        }

        var scanCts = CancellationTokenSource.CreateLinkedTokenSource(engineCts.Token);
        var prevScanCts = Interlocked.Exchange(ref _mtuScanCts, scanCts);
        if (prevScanCts is not null)
        {
            try
            {
                using (prevScanCts)
                {
                    prevScanCts.Cancel();
                }
            }
            catch (Exception ex) when (ex is ObjectDisposedException or AggregateException)
            {
                //подавление ошибки отмены предыдущего токена сканирования
            }
        }

        var token = scanCts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                if (delayMs > 0)
                {
                    await Task.Delay(delayMs, token).ConfigureAwait(false);
                }

                if (!token.IsCancellationRequested && IsConnected)
                {
                    _ = await ScanAndLockOptimalMtuAsync(token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or TimeoutException or IOException
                                           or SocketException)
            {
                //подавление отмены задачи фонового замера mtu
            }
        }, token);
    }

    //двунаправленное зондирование (downlink burst + uplink probe) для нахождения и фиксации оптимального mtu
    public async Task<int> ScanAndLockOptimalMtuAsync(CancellationToken ct = default)
    {
        var transport = _transport;
        if (!IsConnected || transport is null || Interlocked.CompareExchange(ref _isScanningMtu, 1, 0) != 0)
        {
            return SmartMtuEngine.CurrentMtu;
        }

        try
        {
            EmitStatus(VpnStatusMessages.ScanningMtuHole(SmartMtuEngine.MaxMtu, SmartMtuEngine.MinMtu));
            var burstResults = await transport.MeasureBurstMtuAsync(ct).ConfigureAwait(false);
            var optimalMtu = SmartMtuEngine.DefaultMtu;

            if (burstResults.Length > 0)
            {
                var downlinkMax = burstResults.Max();

                //проверяем проходимость найденного кандидата и в обратном направлении (uplink probe)
                var steps = SmartMtuEngine.MtuEscalationSteps;
                for (var i = steps.Length - 1; i >= 0; i--)
                {
                    var candidate = steps[i];
                    if (candidate > downlinkMax)
                    {
                        continue;
                    }

                    if (!await transport.ProbeMtuAsync(candidate, ct).ConfigureAwait(false))
                    {
                        continue;
                    }

                    optimalMtu = candidate;
                    break;
                }

                EmitStatus(VpnStatusMessages.MtuHoleFound(optimalMtu));
            }
            else
            {
                optimalMtu = await transport.ProbeMtuAsync(SmartMtuEngine.DefaultMtu, ct).ConfigureAwait(false)
                    ? SmartMtuEngine.DefaultMtu
                    : SmartMtuEngine.MinMtu;
            }

            SmartMtuEngine.CurrentMtu = optimalMtu;
            EmitStatus(VpnStatusMessages.MtuSyncingWithServer(SmartMtuEngine.CurrentMtu));
            await transport.SendMtuSyncAsync(optimalMtu).ConfigureAwait(false);
            OnMtuUpdated?.Invoke(optimalMtu);
            EmitStatus(VpnStatusMessages.MtuLocked(SmartMtuEngine.CurrentMtu));
            return SmartMtuEngine.CurrentMtu;
        }
        finally
        {
            Volatile.Write(ref _isScanningMtu, 0);
        }
    }

    //запуск фонового мониторинга трафика и обнаружения мертвого канала
    private void StartTrafficMonitor()
    {
        if (!TryGetActiveEngineToken(out var token))
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            long lastSent = 0;
            long lastReceived = 0;
            long controlStallStartSent = 0;
            long dataStallStartSent = 0;
            long windowLargeTx = 0;
            long windowLargeRx = 0;
            var windowTicks = 0;
            var mtuBlackholeWindows = 0;
            var controlDeadTicks = 0;
            var dataStallTicks = 0;
            var idleTicks = 0;

            OnPingUpdated += OnPing;

            try
            {
                while (!token.IsCancellationRequested)
                {
                    var currentSent = TotalBytesSent;
                    var currentReceived = TotalBytesReceived;
                    OnTrafficUpdated?.Invoke(currentSent, currentReceived);

                    var armedTicks = Volatile.Read(ref _watchdogArmedTicks);
                    if (armedTicks == 0)
                    {
                        controlDeadTicks = 0;
                        dataStallTicks = 0;
                        idleTicks = 0;
                        windowTicks = 0;
                        mtuBlackholeWindows = 0;
                        lastSent = currentSent;
                        lastReceived = currentReceived;
                        controlStallStartSent = currentSent;
                        dataStallStartSent = currentSent;
                        windowLargeTx = Volatile.Read(ref _largeTxPackets);
                        windowLargeRx = Volatile.Read(ref _largeRxPackets);
                        await Task.Delay(200, token).ConfigureAwait(false);
                        continue;
                    }

                    if (currentSent > lastSent && currentReceived == lastReceived)
                    {
                        controlDeadTicks++;
                        dataStallTicks++;
                        idleTicks = 0;
                        var elapsedMs = Environment.TickCount64 - armedTicks;
                        var controlStallBytes = currentSent - controlStallStartSent;
                        var dataStallBytes = currentSent - dataStallStartSent;

                        //ранний эхо-зонд при застое rx для быстрой проверки канала (зондируем на 3с и 5с)
                        if (ShouldSendWatchdogPing(controlDeadTicks))
                        {
                            _ = _transport?.SendPingProbeAsync();
                        }

                        //раннее переключение по кольцу: либо замолчал контрольный канал (нет pong), либо явный data-plane blackhole (>=32кб tx / 0 rx)
                        var rotateReason = ShouldRotateForRxStall(controlDeadTicks, controlStallBytes)
                            ? "MidSessionRxStall"
                            : ShouldRotateForDataPlaneBlackhole(dataStallTicks, dataStallBytes)
                                ? "DataPlaneBlackhole"
                                : null;

                        if (rotateReason is not null)
                        {
                            var rotated = await TryRotateProtocolAsync(rotateReason, token).ConfigureAwait(false);
                            if (rotated)
                            {
                                controlDeadTicks = 0;
                                dataStallTicks = 0;
                                idleTicks = 0;
                                lastSent = TotalBytesSent;
                                lastReceived = TotalBytesReceived;
                                controlStallStartSent = lastSent;
                                dataStallStartSent = lastSent;
                                continue;
                            }
                        }

                        var isInitialBlackhole = IsInitialBlackhole(
                            currentSent,
                            currentReceived,
                            elapsedMs,
                            dataStallBytes,
                            controlDeadTicks);

                        var isDead = IsDeadConnection(
                            isInitialBlackhole,
                            currentReceived,
                            controlStallBytes,
                            dataStallBytes,
                            controlDeadTicks,
                            dataStallTicks);

                        if (isDead)
                        {
                            if (await TryRotateProtocolAsync("DeadConnectionRecovery", token).ConfigureAwait(false))
                            {
                                controlDeadTicks = 0;
                                dataStallTicks = 0;
                                idleTicks = 0;
                                lastSent = TotalBytesSent;
                                lastReceived = TotalBytesReceived;
                                controlStallStartSent = lastSent;
                                dataStallStartSent = lastSent;
                                continue;
                            }

                            AppLogger.LogWarning(
                                $"[ENGINE] Dead connection detected across entire ring. InitialBlackhole={isInitialBlackhole}, TX={currentSent}, RX={currentReceived}, StallTX={dataStallBytes}, ControlDeadTicks={controlDeadTicks}, DataStallTicks={dataStallTicks}");
                            OnDeadConnectionDetected?.Invoke();
                            break;
                        }
                    }
                    else if (currentReceived > lastReceived)
                    {
                        controlDeadTicks = 0;
                        dataStallTicks = 0;
                        idleTicks = 0;
                        controlStallStartSent = currentSent;
                        dataStallStartSent = currentSent;
                    }
                    else
                    {
                        idleTicks++;
                        //контроль тихой заморозки без активного tx (протухший keepalive/edge у cloudflare или тспу)
                        var lastHealthy = Volatile.Read(ref _lastHealthyRxTicks);
                        if (lastHealthy > 0)
                        {
                            var silenceSec = (Stopwatch.GetTimestamp() - lastHealthy) / (double)Stopwatch.Frequency;
                            switch (silenceSec)
                            {
                                case >= 18.0 when Environment.TickCount64 - armedTicks >= 5000 &&
                                                  await TryRotateProtocolAsync("PongSilenceTimeout", token).ConfigureAwait(false):
                                    controlDeadTicks = 0;
                                    dataStallTicks = 0;
                                    idleTicks = 0;
                                    lastSent = TotalBytesSent;
                                    lastReceived = TotalBytesReceived;
                                    controlStallStartSent = lastSent;
                                    dataStallStartSent = lastSent;
                                    continue;
                                case >= 14.0 when idleTicks % 10 == 0:
                                    _ = _transport?.SendPingProbeAsync();
                                    break;
                            }
                        }
                    }

                    windowTicks++;
                    if (windowTicks >= 25)
                    {
                        windowTicks = 0;
                        var curLargeTx = Volatile.Read(ref _largeTxPackets);
                        var curLargeRx = Volatile.Read(ref _largeRxPackets);
                        var deltaLargeTx = curLargeTx - windowLargeTx;
                        var deltaLargeRx = curLargeRx - windowLargeRx;
                        windowLargeTx = curLargeTx;
                        windowLargeRx = curLargeRx;

                        if (SmartMtuEngine.CurrentMtu > SmartMtuEngine.MinMtu && Volatile.Read(ref _isScanningMtu) == 0)
                        {
                            if (deltaLargeTx >= 10 && deltaLargeRx == 0 && currentReceived == lastReceived)
                            {
                                mtuBlackholeWindows++;
                                if (mtuBlackholeWindows >= 3)
                                {
                                    mtuBlackholeWindows = 0;
                                    var fallbackMtu = SmartMtuEngine.CurrentMtu > 1300 ? 1280 : SmartMtuEngine.MinMtu;
                                    SmartMtuEngine.CurrentMtu = fallbackMtu;
                                    _ = _transport?.SendMtuSyncAsync(fallbackMtu);
                                    OnMtuUpdated?.Invoke(fallbackMtu);
                                    AppLogger.LogWarning(
                                        $"[SMART MTU] Mid-session MTU blackhole detected (LargeTX={deltaLargeTx}, RX=0). Stepped down to {fallbackMtu}B and rescheduling scan.");
                                    ScheduleSmartMtuScan(4000);
                                }
                            }
                            else
                            {
                                mtuBlackholeWindows = 0;
                            }
                        }
                        else
                        {
                            mtuBlackholeWindows = 0;
                        }
                    }

                    lastSent = currentSent;
                    lastReceived = currentReceived;
                    await Task.Delay(200, token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                //ожидаемая остановка фонового сторожа mtu
            }
            catch (ObjectDisposedException)
            {
                //источник отмены освобожден при остановке движка
            }
            finally
            {
                OnPingUpdated -= OnPing;
            }

            return;

            void OnPing(long _)
            {
                //живой cmdpong сбрасывает таймер контрольного канала, но не скрывает data-plane blackhole при большом tx
                controlDeadTicks = 0;
                controlStallStartSent = TotalBytesSent;
            }
        }, token);
    }

    //проверка момента отправки активного эхо-зонда при застое входящего трафика
    internal static bool ShouldSendWatchdogPing(int deadTicks) =>
        deadTicks is 15 or 25 || deadTicks >= 35 && deadTicks % 15 == 0;

    //проверка необходимости ранней ротации протокола при зависании контрольного канала
    internal static bool ShouldRotateForRxStall(int controlDeadTicks, long bytesSentDuringStall) =>
        controlDeadTicks >= 55 || controlDeadTicks >= 45 && bytesSentDuringStall >= 4096;

    //проверка провала плоскости данных (cmdpong идет, но >=32кб трафика ушли без единого ответного ip-пакета)
    internal static bool ShouldRotateForDataPlaneBlackhole(int dataStallTicks, long bytesSentDuringDataStall) =>
        dataStallTicks >= 60 && bytesSentDuringDataStall >= 32768;

    //проверка начального blackhole-сценария сразу после старта сессии
    internal static bool IsInitialBlackhole(
        long currentSent,
        long currentReceived,
        long elapsedMs,
        long dataStallBytes,
        int controlDeadTicks)
    {
        if (currentReceived >= 5000 || controlDeadTicks < 55)
        {
            return false;
        }

        return elapsedMs is >= 10000 and < 60000
            && (currentSent > 12000 || dataStallBytes > 8192);
    }

    //проверка полной деградации канала для запуска восстановления протокола
    internal static bool IsDeadConnection(
        bool isInitialBlackhole,
        long currentReceived,
        long controlStallBytes,
        long dataStallBytes,
        int controlDeadTicks,
        int dataStallTicks)
    {
        if (isInitialBlackhole || controlDeadTicks >= 90)
        {
            return true;
        }

        if (dataStallBytes >= 65536 && dataStallTicks >= 90)
        {
            return true;
        }

        if (controlStallBytes > 32768 && controlDeadTicks >= 65)
        {
            return true;
        }

        return currentReceived < 5000 && controlDeadTicks >= 70;
    }
}
