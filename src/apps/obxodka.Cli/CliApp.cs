using System.Security.Principal;

namespace obxodka.Cli;

//основной обработчик команд кроссплатформенного cli клиента obxodka
public sealed class CliApp : IDisposable
{
    private static readonly Dictionary<string, (string Key, bool DefaultBool)> s_configKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["kill-switch"] = (AppPreferenceKeys.KillSwitch, true),
        ["adblock"] = (AppPreferenceKeys.UseAdblockDns, false),
        ["block-ipv6"] = (AppPreferenceKeys.BlockIpv6, false),
        ["auto-reconnect"] = (AppPreferenceKeys.AutoReconnect, true),
        ["force-websocket"] = (AppPreferenceKeys.ForceWebSocket, false),
        ["bypass-ru"] = (AppPreferenceKeys.BypassRuSites, true),
        ["sync-timezone"] = (AppPreferenceKeys.SyncTimeZoneWithServer, false)
    };

    private static readonly Dictionary<char, string> s_cyrillicToLatin = new()
    {
        ['а'] = "a",
        ['б'] = "b",
        ['в'] = "v",
        ['г'] = "g",
        ['д'] = "d",
        ['е'] = "e",
        ['ё'] = "e",
        ['ж'] = "zh",
        ['з'] = "z",
        ['и'] = "i",
        ['й'] = "y",
        ['к'] = "k",
        ['л'] = "l",
        ['м'] = "m",
        ['н'] = "n",
        ['о'] = "o",
        ['п'] = "p",
        ['р'] = "r",
        ['с'] = "s",
        ['т'] = "t",
        ['у'] = "u",
        ['ф'] = "f",
        ['х'] = "h",
        ['ц'] = "ts",
        ['ч'] = "ch",
        ['ш'] = "sh",
        ['щ'] = "sch",
        ['ъ'] = "",
        ['ы'] = "y",
        ['ь'] = "",
        ['э'] = "e",
        ['ю'] = "yu",
        ['я'] = "ya"
    };

    private readonly HttpMessageHandler _httpHandler;
    private readonly HttpClient _httpClient;
    private readonly ApiService _apiService;

    public CliApp()
    {
        _httpHandler = ApiService.CreateDefaultHandler();
        _httpClient = new HttpClient(_httpHandler, disposeHandler: false)
        {
            Timeout = TimeSpan.FromSeconds(30),
            DefaultRequestVersion = new Version(1, 1),
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact
        };
        _apiService = new ApiService(_httpClient);
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _httpHandler.Dispose();
    }

    //точка маршрутизации разобранной команды cli
    public async Task<int> RunAsync(string[] args, CancellationToken ct = default)
    {
        var parsed = CliCommandParser.Parse(args);
        if (parsed.Command == "help" || parsed.HasFlag("help"))
        {
            PrintHelp();
            return 0;
        }

        return parsed.Command switch
        {
            "version" => PrintVersion(),
            "login" => await HandleLoginAsync(parsed, ct).ConfigureAwait(false),
            "logout" => await HandleLogoutAsync(parsed).ConfigureAwait(false),
            "whoami" => await HandleWhoAmIAsync(parsed, ct).ConfigureAwait(false),
            "servers" => await HandleServersAsync(parsed, ct).ConfigureAwait(false),
            "connect" => await HandleConnectAsync(parsed, ct).ConfigureAwait(false),
            "disconnect" => HandleDisconnect(parsed),
            "status" => await HandleStatusAsync(parsed, ct).ConfigureAwait(false),
            "config" => HandleConfig(parsed),
            "split" => HandleSplit(parsed),
            "diag" => await HandleDiagAsync(parsed, ct).ConfigureAwait(false),
            "alias" => HandleAlias(parsed),
            "completion" => HandleCompletion(parsed),
            _ => PrintUnknownCommand(parsed.Command)
        };
    }

    //генерация понятного короткого идентификатора сервера с транслитерацией
    public static string BuildServerSlug(VpnServerDto server)
    {
        var raw = server.Location.ToLowerInvariant();
        var sb = new StringBuilder(raw.Length);
        var prevDash = false;

        foreach (var ch in raw)
        {
            if (char.IsAsciiLetterOrDigit(ch))
            {
                _ = sb.Append(ch);
                prevDash = false;
            }
            else if (s_cyrillicToLatin.TryGetValue(ch, out var latin))
            {
                if (latin.Length > 0)
                {
                    _ = sb.Append(latin);
                    prevDash = false;
                }
            }
            else if (!prevDash && sb.Length > 0)
            {
                _ = sb.Append('-');
                prevDash = true;
            }
        }

        var slug = sb.ToString().Trim('-');
        if (string.IsNullOrWhiteSpace(slug))
        {
            return server.Ip;
        }

        //сокращаем длинные названия до компактного читаемого алиаса
        var parts = slug.Split('-', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 3)
        {
            var country = parts[0].Length > 3 ? parts[0][..3] : parts[0];
            var city = parts[1].Length > 3 ? parts[1][..3] : parts[1];
            var tag = parts[2] == "cloudflare" ? "cf" : parts[2].Length > 4 ? parts[2][..4] : parts[2];
            return $"{country}-{city}-{tag}";
        }

        if (parts.Length == 2)
        {
            var country = parts[0].Length > 3 ? parts[0][..3] : parts[0];
            var city = parts[1].Length > 4 ? parts[1][..4] : parts[1];
            return $"{country}-{city}";
        }

        return slug.Length > 16 ? slug[..16] : slug;
    }

    //вход по одноразовому коду на email
    private async Task<int> HandleLoginAsync(CliParsedCommand cmd, CancellationToken ct)
    {
        var email = cmd.GetOption("email") ?? (cmd.PositionalArgs.Count > 0 ? cmd.PositionalArgs[0] : null);
        if (string.IsNullOrWhiteSpace(email))
        {
            Console.Write($"  {CliAnsiUi.PaintBold("›", CliAnsiUi.Cyan)} Email: ");
            email = Console.ReadLine()?.Trim();
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            CliAnsiUi.PrintError(LocalizationService.Get("Cli_EnterEmailHint", "Specify email (e.g. obx auth --email user@example.com)."));
            return 2;
        }

        var code = cmd.GetOption("code");
        if (string.IsNullOrWhiteSpace(code))
        {
            var (sent, sendErr) = await CliAnsiUi.RunWithSpinnerAsync(
                LocalizationService.Format("Cli_SendingCodeFmt", "Sending verification code to {0}...", email),
                () => _apiService.RequestCodeAsync(new EmailAuthRequest(email), ct),
                ct).ConfigureAwait(false);
            if (!sent)
            {
                CliAnsiUi.PrintError(LocalizationService.Format(
                    "Cli_SendCodeFailedFmt",
                    "Failed to send code: {0}",
                    sendErr ?? LocalizationService.Get("UiAv_NetErrorShort", "network error")));
                return 1;
            }

            CliAnsiUi.PrintSuccess(LocalizationService.Format("Cli_CodeSentToFmt", "Verification code sent to {0}.", email));
            Console.Write($"  {CliAnsiUi.PaintBold("›", CliAnsiUi.Cyan)} {LocalizationService.Get("Cli_EnterCodePrompt", "Enter code from email: ")}");
            code = Console.ReadLine()?.Trim();
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            CliAnsiUi.PrintError(LocalizationService.Get("Cli_NoCodeEntered", "Verification code was not entered."));
            return 2;
        }

        var req = new EmailVerifyRequest(email, code, PlatformServices.DeviceInfo.DeviceId, PlatformServices.DeviceInfo.Name);
        var (ok, data, verifyErr) = await CliAnsiUi.RunWithSpinnerAsync(
            LocalizationService.Get("Cli_VerifyingSession", "Verifying code and issuing session..."),
            () => _apiService.VerifyCodeAsync(req, ct),
            ct).ConfigureAwait(false);
        if (!ok || data is null)
        {
            CliAnsiUi.PrintError(LocalizationService.Format(
                "Cli_AuthFailedFmt",
                "Authorization failed: {0}",
                verifyErr ?? LocalizationService.Get("Cli_InvalidCodeShort", "invalid code")));
            return 1;
        }

        var session = new UserSession
        {
            Email = string.IsNullOrWhiteSpace(data.Email) ? email : data.Email,
            IsLoggedIn = true,
            JwtToken = data.Token,
            VpnConfig = data.VpnConfig,
            SubscriptionUntil = data.SubscriptionUntil,
            BalanceSeconds = data.BalanceSeconds
        };
        await AuthManager.SaveSessionAsync(session).ConfigureAwait(false);

        if (cmd.IsJson)
        {
            var hours = Math.Round(TimeSpan.FromSeconds(Math.Max(0, session.BalanceSeconds)).TotalHours, 1);
            var output = new CliWhoAmIOutput(true, session.Email, session.BalanceSeconds, hours);
            Console.WriteLine(JsonSerializer.Serialize(output, CliJsonContext.Default.CliWhoAmIOutput));
        }
        else
        {
            CliAnsiUi.PrintSuccess(LocalizationService.Format("Cli_LoginSuccessFmt", "Signed in: {0}", CliAnsiUi.PaintBold(session.Email, CliAnsiUi.Cyan)));
        }

        return 0;
    }

    //выход из аккаунта и очистка локальных токенов
    private static async Task<int> HandleLogoutAsync(CliParsedCommand cmd)
    {
        await AuthManager.ClearSessionAsync().ConfigureAwait(false);
        if (cmd.IsJson)
        {
            Console.WriteLine(/*lang=json,strict*/ "{\"loggedIn\":false}");
        }
        else
        {
            CliAnsiUi.PrintSuccess(LocalizationService.Get("Cli_LogoutSuccess", "Session cleared, local tokens removed."));
        }

        return 0;
    }

    //отображение текущего пользователя и баланса времени
    private async Task<int> HandleWhoAmIAsync(CliParsedCommand cmd, CancellationToken ct)
    {
        var session = await AuthManager.LoadSessionAsync().ConfigureAwait(false);
        if (!session.IsLoggedIn)
        {
            if (cmd.IsJson)
            {
                Console.WriteLine(JsonSerializer.Serialize(new CliWhoAmIOutput(false, null, 0, 0), CliJsonContext.Default.CliWhoAmIOutput));
            }
            else
            {
                CliAnsiUi.PrintWarn(LocalizationService.Get("Cli_NotAuthorizedWarn", "Not signed in. Run: obx auth"));
            }

            return 1;
        }

        var (ok, profile, _) = cmd.IsJson
            ? await _apiService.GetProfileAsync(ct: ct).ConfigureAwait(false)
            : await CliAnsiUi.RunWithSpinnerAsync(LocalizationService.Get("Cli_LoadingProfile", "Loading profile..."), () => _apiService.GetProfileAsync(ct: ct), ct).ConfigureAwait(false);
        var balanceSec = ok && profile is not null ? profile.BalanceSeconds : session.BalanceSeconds;
        var span = TimeSpan.FromSeconds(Math.Max(0, balanceSec));
        var hours = Math.Round(span.TotalHours, 1);

        if (cmd.IsJson)
        {
            var output = new CliWhoAmIOutput(true, session.Email, balanceSec, hours);
            Console.WriteLine(JsonSerializer.Serialize(output, CliJsonContext.Default.CliWhoAmIOutput));
            return 0;
        }

        var balanceText = balanceSec > 0
            ? CliAnsiUi.PaintBold(
                $"{LocalizationService.Format("UiAv_BalanceHoursFmt", "{0:F1} h", hours)} ({LocalizationService.Format("UiAv_BalanceDaysFmt", "{0} d {1} h", (int)span.TotalDays, span.Hours)})",
                CliAnsiUi.Green)
            : CliAnsiUi.Paint(LocalizationService.Get("Cli_ZeroBalanceTopUp", "0 h (top up balance)"), CliAnsiUi.Amber);
        CliAnsiUi.RenderCard(
            LocalizationService.Get("Cli_ProfileCardTitle", "OBXODKA PROFILE"),
            [
                (LocalizationService.Get("UiAv_AccountLabel", "Account"), CliAnsiUi.PaintBold(session.Email ?? "—", CliAnsiUi.White)),
                (LocalizationService.Get("Cli_BalanceLabel", "Balance"), balanceText)
            ]);
        return 0;
    }

    //получение списка серверов с параллельным tcp пингом и красивой таблицей
    private async Task<int> HandleServersAsync(CliParsedCommand cmd, CancellationToken ct)
    {
        var (ok, servers, err) = cmd.IsJson
            ? await _apiService.GetServersAsync(ct: ct).ConfigureAwait(false)
            : await CliAnsiUi.RunWithSpinnerAsync(LocalizationService.Get("Cli_FetchingServers", "Fetching server list..."), () => _apiService.GetServersAsync(ct: ct), ct).ConfigureAwait(false);
        if (!ok || servers is null || servers.Count == 0)
        {
            CliAnsiUi.PrintError(LocalizationService.Format(
                "UiAv_LoadServersFailed",
                "Failed to load servers: {0}",
                err ?? LocalizationService.Get("UiAv_ListEmpty", "list is empty")));
            return 1;
        }

        var doPing = cmd.HasFlag("ping");
        int?[] pings;
        if (doPing)
        {
            async Task<int?[]> PingAllAsync() =>
                await Task.WhenAll(servers.Select(s => MeasureTcpPingMsAsync(s.Ip, s.Port, ct))).ConfigureAwait(false);

            pings = cmd.IsJson
                ? await PingAllAsync().ConfigureAwait(false)
                : await CliAnsiUi.RunWithSpinnerAsync(
                    LocalizationService.Format("Cli_PingingServersFmt", "Pinging {0} servers...", servers.Count),
                    PingAllAsync,
                    ct).ConfigureAwait(false);
        }
        else
        {
            pings = new int?[servers.Count];
        }

        var usedSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<CliServerOutput> items = [];
        for (var i = 0; i < servers.Count; i++)
        {
            var s = servers[i];
            var baseSlug = BuildServerSlug(s);
            var slug = baseSlug;
            var suffix = 2;
            while (!usedSlugs.Add(slug))
            {
                slug = $"{baseSlug}-{suffix++}";
            }

            var displayLocation = ServerLocationFormatter.Format(s);
            items.Add(new CliServerOutput(slug, displayLocation, displayLocation, s.Ip, s.Port, pings[i]));
        }

        if (cmd.IsJson)
        {
            Console.WriteLine(JsonSerializer.Serialize(items, CliJsonContext.Default.ListCliServerOutput));
            return 0;
        }

        string[] headers = doPing
            ? ["ID", LocalizationService.Get("Cli_ColLocation", "LOCATION"), LocalizationService.Get("Cli_ColAddress", "ADDRESS"), LocalizationService.Get("Cli_ColPing", "PING")]
            : ["ID", LocalizationService.Get("Cli_ColLocation", "LOCATION"), LocalizationService.Get("Cli_ColAddress", "ADDRESS"), LocalizationService.Get("Cli_ColStatus", "STATUS")];
        List<string[]> rows = [];
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var lastCol = doPing
                ? CliAnsiUi.FormatPingBadge(item.PingMs)
                : servers[i].IsOnline ? CliAnsiUi.Paint("● online", CliAnsiUi.Green) : CliAnsiUi.Paint("○ offline", CliAnsiUi.Red);
            rows.Add(
            [
                CliAnsiUi.PaintBold(item.Id, CliAnsiUi.Cyan),
                CliAnsiUi.Paint(item.Location, CliAnsiUi.White),
                CliAnsiUi.Paint($"{item.Ip}:{item.Port}", CliAnsiUi.Muted),
                lastCol
            ]);
        }

        CliAnsiUi.RenderTable(headers, rows, [false, false, false, true]);
        CliAnsiUi.PrintInfo(LocalizationService.Format("Cli_ConnectHintFmt", "Connect: {0}", CliAnsiUi.Paint("obx start " + items[0].Id, CliAnsiUi.Cyan)));
        return 0;
    }

    //подключение к vpn с реальным платформенным адаптером и живым tui-дашбордом
    private async Task<int> HandleConnectAsync(CliParsedCommand cmd, CancellationToken ct)
    {
        var session = await AuthManager.LoadSessionAsync().ConfigureAwait(false);
        if (!session.IsLoggedIn)
        {
            CliAnsiUi.PrintError(LocalizationService.Get("Cli_NotAuthorizedConnectError", "Not signed in. First run: obx auth"));
            return 1;
        }

        //проверяем права доступа до поднятия ядра чтобы не ловить ложное подключение
        var (hasPriv, privNote) = CheckTunnelPrivileges();
        if (!hasPriv)
        {
            if (cmd.IsJson)
            {
                await Console.Error.WriteLineAsync($"{{\"error\":\"{System.Text.Json.JsonEncodedText.Encode(privNote)}\"}}".AsMemory(), ct).ConfigureAwait(false);
            }
            else
            {
                var hint = OperatingSystem.IsWindows()
                    ? LocalizationService.Get("Cli_HintWinAdmin", "Open PowerShell as Administrator and run: obx start")
                    : LocalizationService.Get("Cli_HintLinuxSudo", "Run with: sudo obxodka start (or sudo obx start)");
                CliAnsiUi.RenderCard(
                    LocalizationService.Get("Cli_AdminRequiredTitle", "ADMINISTRATOR PRIVILEGES REQUIRED"),
                    [
                        (LocalizationService.Get("Cli_ReasonLabel", "Reason"), CliAnsiUi.Paint(privNote, CliAnsiUi.Red)),
                        (LocalizationService.Get("Cli_SolutionLabel", "Solution"), CliAnsiUi.Paint(hint, CliAnsiUi.Cyan))
                    ],
                    CliAnsiUi.Red);
            }

            return 1;
        }

        var requestedProtocol = cmd.GetOption("protocol") ?? cmd.GetOption("proto");
        string? previousProtocol = null;
        if (!string.IsNullOrWhiteSpace(requestedProtocol))
        {
            if (!ProtocolPipelineRegistry.TryParsePreferredProtocol(requestedProtocol, out var normalizedProtocol))
            {
                CliAnsiUi.PrintError(LocalizationService.Format("Cli_UnknownProtoFmt", "Unknown protocol '{0}'. Available: auto, stream, ws, xhttp, reality", requestedProtocol));
                return 2;
            }

            previousProtocol = ProtocolPipelineRegistry.GetPreferredProtocol();
            _ = ProtocolPipelineRegistry.SetPreferredProtocol(normalizedProtocol);
        }

        using var protocolRestoreScope = previousProtocol is not null
            ? new ProtocolRestoreScope(previousProtocol)
            : null;

        ApplyConnectFlagsToPreferences(cmd);

        var (ok, servers, err) = cmd.IsJson
            ? await _apiService.GetServersAsync(ct: ct).ConfigureAwait(false)
            : await CliAnsiUi.RunWithSpinnerAsync(LocalizationService.Get("Cli_FindingBestServer", "Finding optimal server..."), () => _apiService.GetServersAsync(ct: ct), ct).ConfigureAwait(false);
        if (!ok || servers is null || servers.Count == 0)
        {
            CliAnsiUi.PrintError(LocalizationService.Format(
                "UiAv_LoadServersFailed",
                "Failed to load servers: {0}",
                err ?? LocalizationService.Get("Cli_NoAvailableServers", "no available servers")));
            return 1;
        }

        var requested = cmd.GetOption("server") ?? (cmd.PositionalArgs.Count > 0 ? cmd.PositionalArgs[0] : null);
        var selected = SelectServer(servers, requested);
        if (selected is null)
        {
            CliAnsiUi.PrintError(LocalizationService.Format("Cli_ServerNotFoundFmt", "Server '{0}' not found. Check list: obx servers", requested ?? string.Empty));
            return 2;
        }

        using var adapterScope = CreatePlatformAdapter();
        if (adapterScope is null)
        {
            CliAnsiUi.PrintError(LocalizationService.Get("UiAv_TunNotSupported", "Current OS does not support TUN connection."));
            return 1;
        }

        var preflightError = await adapterScope.Adapter.RunNetworkPreflightAsync().ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(preflightError))
        {
            CliAnsiUi.PrintError(LocalizationService.Format("Cli_PreflightFailedFmt", "Network check failed: {0}", preflightError));
            return 1;
        }

        var conflict = adapterScope.Adapter.DetectConflictingVpn();
        if (!string.IsNullOrWhiteSpace(conflict) && !cmd.IsJson)
        {
            CliAnsiUi.PrintWarn(LocalizationService.Format("Cli_ThirdPartyVpnFmt", "Third-party VPN detected: {0}", conflict));
        }

        using var orchestrator = new VpnSessionOrchestrator(adapterScope.Adapter);
        var startedAt = DateTimeOffset.UtcNow;
        var currentState = AppVpnState.Connecting;
        long lastRxSpeed = 0;
        long lastTxSpeed = 0;
        string? lastError = null;
        var recentLogs = new Queue<string>(8);
        var logLock = new Lock();

        void PushLog(string line)
        {
            lock (logLock)
            {
                if (recentLogs.Count >= 6)
                {
                    _ = recentLogs.Dequeue();
                }

                recentLogs.Enqueue($"[{DateTime.Now:HH:mm:ss}] {line}");
            }
        }

        void PersistState()
        {
            var runtime = new CliRuntimeState(
                Environment.ProcessId,
                currentState.ToString(),
                ServerLocationFormatter.Format(selected),
                selected.Ip,
                selected.Port,
                OctopusEngine.Current.ActiveProtocol,
                startedAt,
                OctopusEngine.Current.TotalBytesReceived,
                OctopusEngine.Current.TotalBytesSent,
                Volatile.Read(ref lastRxSpeed),
                Volatile.Read(ref lastTxSpeed),
                SmartMtuEngine.CurrentMtu,
                PlatformServices.Preferences.Get(AppPreferenceKeys.KillSwitch, true),
                PlatformServices.Preferences.Get(AppPreferenceKeys.UseAdblockDns, false),
                PlatformServices.Preferences.Get(AppPreferenceKeys.BlockIpv6, false));
            CliRuntimeStateStore.Save(runtime);
        }

        orchestrator.OnStateChanged += state =>
        {
            currentState = state;
            PushLog(LocalizationService.Format("Cli_LogStateFmt", "State: {0}", state));
            PersistState();
        };

        orchestrator.OnTrafficUpdated += stats =>
        {
            _ = Interlocked.Exchange(ref lastRxSpeed, stats.DownloadSpeedBps);
            _ = Interlocked.Exchange(ref lastTxSpeed, stats.UploadSpeedBps);
            PersistState();
        };

        orchestrator.OnLogUpdated += PushLog;
        orchestrator.OnErrorOccurred += error =>
        {
            lastError = error;
            PushLog(LocalizationService.Format("Cli_LogErrorFmt", "ERROR: {0}", error));
        };
        orchestrator.OnForceLogoutRequested += reason =>
        {
            lastError = LocalizationService.Format("Cli_ReloginRequiredFmt", "Sign-in required: {0}", reason);
            PushLog(lastError);
        };

        using var stopCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        void OnCancelKeyPress(object? _, ConsoleCancelEventArgs e)
        {
            e.Cancel = true;
            stopCts.Cancel();
        }

        Console.CancelKeyPress += OnCancelKeyPress;

        using var sigTerm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx =>
        {
            ctx.Cancel = true;
            stopCts.Cancel();
        });

        try
        {
            PersistState();
            var fallbacks = servers.Where(s => s.Ip != selected.Ip).ToList();

            if (cmd.IsJson)
            {
                await orchestrator.StartVpnAsync(selected.Ip, selected.Port, fallbacks).ConfigureAwait(false);
            }
            else
            {
                _ = await CliAnsiUi.RunWithSpinnerAsync(
                    LocalizationService.Format("Cli_ConnectingToFmt", "Connecting to {0} ({1}:{2})...", ServerLocationFormatter.Format(selected), selected.Ip, selected.Port),
                    async () =>
                    {
                        await orchestrator.StartVpnAsync(selected.Ip, selected.Port, fallbacks).ConfigureAwait(false);
                        return true;
                    },
                    stopCts.Token).ConfigureAwait(false);
            }

            //строгая проверка: если оркестратор не вышел в Connected — немедленно завершаем с ошибкой
            if (orchestrator.CurrentState != AppVpnState.Connected)
            {
                var reason = lastError ?? LocalizationService.Format("Cli_ConnectFailedStateFmt", "Failed to establish connection (state: {0}).", orchestrator.CurrentState);
                if (cmd.IsJson)
                {
                    await Console.Error.WriteLineAsync($"{{\"state\":\"{orchestrator.CurrentState}\",\"error\":\"{System.Text.Json.JsonEncodedText.Encode(reason)}\"}}".AsMemory(), ct).ConfigureAwait(false);
                }
                else
                {
                    CliAnsiUi.RenderCard(
                        LocalizationService.Get("Cli_ConnectionErrorTitle", "CONNECTION ERROR"),
                        [
                            (LocalizationService.Get("Cli_Server", "Server"), CliAnsiUi.Paint($"{ServerLocationFormatter.Format(selected)} ({selected.Ip}:{selected.Port})", CliAnsiUi.White)),
                            (LocalizationService.Get("Cli_ColStatus", "STATUS"), CliAnsiUi.PaintBold(orchestrator.CurrentState.ToString(), CliAnsiUi.Red)),
                            (LocalizationService.Get("Cli_DetailsLabel", "Details"), CliAnsiUi.Paint(reason, CliAnsiUi.Red))
                        ],
                        CliAnsiUi.Red);
                }

                await orchestrator.StopVpnAsync().ConfigureAwait(false);
                return 1;
            }

            if (cmd.IsJson)
            {
                var snap = CliRuntimeStateStore.Load();
                if (snap is not null)
                {
                    Console.WriteLine(JsonSerializer.Serialize(snap, CliJsonContext.Default.CliRuntimeState));
                }

                try
                {
                    await Task.Delay(Timeout.Infinite, stopCts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    //штатная остановка
                }
            }
            else
            {
                await RunLiveDashboardLoopAsync(
                    selected,
                    startedAt,
                    () => currentState,
                    () => Volatile.Read(ref lastRxSpeed),
                    () => Volatile.Read(ref lastTxSpeed),
                    () =>
                    {
                        lock (logLock)
                        {
                            return [.. recentLogs];
                        }
                    },
                    stopCts).ConfigureAwait(false);
            }

            if (cmd.IsJson)
            {
                await orchestrator.StopVpnAsync().ConfigureAwait(false);
            }
            else
            {
                _ = await CliAnsiUi.RunWithSpinnerAsync(
                    LocalizationService.Get("Cli_DisconnectingTunnel", "Disconnecting tunnel and rolling back system routes..."),
                    async () =>
                    {
                        await orchestrator.StopVpnAsync().ConfigureAwait(false);
                        return true;
                    },
                    CancellationToken.None).ConfigureAwait(false);
                CliAnsiUi.PrintSuccess(LocalizationService.Get("Cli_DisconnectedRestored", "Tunnel disconnected, routes and DNS restored."));
            }

            return 0;
        }
        finally
        {
            Console.CancelKeyPress -= OnCancelKeyPress;
            CliRuntimeStateStore.Clear();
        }
    }

    //цикл живого дашборда с графиками скорости и горячими клавишами Q / L
    private static async Task RunLiveDashboardLoopAsync(
        VpnServerDto server,
        DateTimeOffset startedAt,
        Func<AppVpnState> getState,
        Func<long> getRxSpeed,
        Func<long> getTxSpeed,
        Func<List<string>> getLogs,
        CancellationTokenSource stopCts)
    {
        List<long> dlHistory = [];
        List<long> ulHistory = [];
        var showLogs = false;
        var renderedLines = 0;

        if (CliAnsiUi.IsInteractive)
        {
            Console.Write("\x1b[?25l");
        }

        try
        {
            while (!stopCts.IsCancellationRequested)
            {
                var state = getState();
                var rx = getRxSpeed();
                var tx = getTxSpeed();
                dlHistory.Add(rx);
                ulHistory.Add(tx);
                if (dlHistory.Count > 24)
                {
                    dlHistory.RemoveAt(0);
                    ulHistory.RemoveAt(0);
                }

                var ks = PlatformServices.Preferences.Get(AppPreferenceKeys.KillSwitch, true);
                var ad = PlatformServices.Preferences.Get(AppPreferenceKeys.UseAdblockDns, false);
                var v6 = PlatformServices.Preferences.Get(AppPreferenceKeys.BlockIpv6, false);

                renderedLines = CliAnsiUi.RenderLiveDashboard(
                    renderedLines,
                    state.ToString(),
                    ServerLocationFormatter.Format(server),
                    $"{server.Ip}:{server.Port}",
                    OctopusEngine.Current.ActiveProtocol ?? "auto",
                    SmartMtuEngine.CurrentMtu,
                    DateTimeOffset.UtcNow - startedAt,
                    rx,
                    tx,
                    OctopusEngine.Current.TotalBytesReceived,
                    OctopusEngine.Current.TotalBytesSent,
                    dlHistory,
                    ulHistory,
                    ks,
                    ad,
                    v6,
                    showLogs,
                    getLogs());

                if (state is AppVpnState.Error or AppVpnState.Disconnected)
                {
                    break;
                }

                //опрос клавиатуры без блокировки
                for (var tick = 0; tick < 5 && !stopCts.IsCancellationRequested; tick++)
                {
                    if (!Console.IsInputRedirected && Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(intercept: true).Key;
                        if (key is ConsoleKey.Q or ConsoleKey.Escape)
                        {
                            await stopCts.CancelAsync().ConfigureAwait(false);
                            break;
                        }

                        if (key == ConsoleKey.L)
                        {
                            showLogs = !showLogs;
                            break;
                        }
                    }

                    try
                    {
                        await Task.Delay(100, stopCts.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
        }
        finally
        {
            if (CliAnsiUi.IsInteractive)
            {
                Console.Write("\x1b[?25h");
            }
        }
    }

    //отправка сигнала остановки запущенному процессу cli туннеля
    private static int HandleDisconnect(CliParsedCommand cmd)
    {
        var state = CliRuntimeStateStore.Load();
        if (state is null || !CliRuntimeStateStore.IsProcessAlive(state.ProcessId))
        {
            CliRuntimeStateStore.Clear();
            if (cmd.IsJson)
            {
                var msgJson = System.Text.Json.JsonEncodedText.Encode(
                    LocalizationService.Get("Cli_NoActiveTunnelJsonMsg", "No active tunnel found"));
                Console.WriteLine($"{{\"disconnected\":false,\"message\":\"{msgJson}\"}}");
            }
            else
            {
                CliAnsiUi.PrintInfo(LocalizationService.Get("Cli_NoActiveTunnelInfo", "No active CLI VPN tunnel found."));
            }

            return 0;
        }

        try
        {
            if (!OperatingSystem.IsWindows())
            {
                using var killProc = Process.Start(new ProcessStartInfo("kill", ["-TERM", state.ProcessId.ToString(CultureInfo.InvariantCulture)])
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                _ = killProc?.WaitForExit(3000);
            }
            else
            {
                using var proc = Process.GetProcessById(state.ProcessId);
                proc.Kill(entireProcessTree: false);
            }

            CliRuntimeStateStore.Clear();
            if (cmd.IsJson)
            {
                Console.WriteLine($"{{\"disconnected\":true,\"pid\":{state.ProcessId}}}");
            }
            else
            {
                CliAnsiUi.PrintSuccess(LocalizationService.Format("Cli_StopSignalSentFmt", "Stop signal sent to PID {0}.", state.ProcessId));
            }

            return 0;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            CliAnsiUi.PrintError(LocalizationService.Format("Cli_StopSignalFailedFmt", "Failed to stop PID {0}: {1}", state.ProcessId, ex.Message));
            return 1;
        }
    }

    //просмотр состояния активного туннеля (разовый или --watch)
    private static async Task<int> HandleStatusAsync(CliParsedCommand cmd, CancellationToken ct)
    {
        var watch = cmd.HasFlag("watch");
        List<long> dlHistory = [];
        List<long> ulHistory = [];
        var prevLines = 0;

        do
        {
            var state = CliRuntimeStateStore.Load();
            var alive = state is not null && CliRuntimeStateStore.IsProcessAlive(state.ProcessId);
            if (!alive && state is not null)
            {
                CliRuntimeStateStore.Clear();
                state = null;
            }

            if (cmd.IsJson)
            {
                Console.WriteLine(state is null
                    ? /*lang=json,strict*/ "{\"state\":\"Disconnected\"}"
                    : JsonSerializer.Serialize(state, CliJsonContext.Default.CliRuntimeState));
            }
            else if (state is null)
            {
                CliAnsiUi.RenderCard(
                    LocalizationService.Get("Cli_StatusCardTitle", "OBXODKA STATUS"),
                    [
                        (LocalizationService.Get("Cli_StateLabel", "State"), CliAnsiUi.PaintBold("○ Disconnected", CliAnsiUi.Muted)),
                        (LocalizationService.Get("Cli_StartCmdLabel", "Start"), CliAnsiUi.Paint("obx start", CliAnsiUi.Cyan))
                    ]);
            }
            else
            {
                dlHistory.Add(state.DownloadSpeedBps);
                ulHistory.Add(state.UploadSpeedBps);
                if (dlHistory.Count > 24)
                {
                    dlHistory.RemoveAt(0);
                    ulHistory.RemoveAt(0);
                }

                prevLines = CliAnsiUi.RenderLiveDashboard(
                    watch ? prevLines : 0,
                    state.State,
                    state.ServerName ?? "—",
                    $"{state.ServerIp}:{state.ServerPort}",
                    state.Protocol ?? "auto",
                    state.Mtu,
                    DateTimeOffset.UtcNow - state.StartedAtUtc,
                    state.DownloadSpeedBps,
                    state.UploadSpeedBps,
                    state.BytesReceived,
                    state.BytesSent,
                    dlHistory,
                    ulHistory,
                    state.KillSwitch,
                    state.AdBlock,
                    state.BlockIpv6,
                    false,
                    []);
            }

            if (!watch)
            {
                break;
            }

            try
            {
                await Task.Delay(1000, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
        while (!ct.IsCancellationRequested);

        return 0;
    }

    //чтение и изменение настроек cli
    private static int HandleConfig(CliParsedCommand cmd)
    {
        var action = cmd.PositionalArgs.Count > 0 ? cmd.PositionalArgs[0].ToLowerInvariant() : "get";
        if (action == "get")
        {
            if (cmd.PositionalArgs.Count >= 2)
            {
                var name = cmd.PositionalArgs[1];
                if (string.Equals(name, "protocol", StringComparison.OrdinalIgnoreCase))
                {
                    var proto = ProtocolPipelineRegistry.GetPreferredProtocol();
                    Console.WriteLine(cmd.IsJson
                        ? $"{{\"protocol\":\"{proto}\"}}"
                        : $"  {CliAnsiUi.Paint("protocol", CliAnsiUi.Cyan)} = {CliAnsiUi.PaintBold(proto, CliAnsiUi.Green)}");
                    return 0;
                }

                if (string.Equals(name, "lang", StringComparison.OrdinalIgnoreCase))
                {
                    var langCode = LocalizationService.CurrentLanguageCode;
                    Console.WriteLine(cmd.IsJson
                        ? $"{{\"lang\":\"{langCode}\"}}"
                        : $"  {CliAnsiUi.Paint("lang", CliAnsiUi.Cyan)} = {CliAnsiUi.PaintBold(langCode, CliAnsiUi.Green)}");
                    return 0;
                }

                if (!s_configKeys.TryGetValue(name, out var meta))
                {
                    CliAnsiUi.PrintError(LocalizationService.Format(
                        "Cli_UnknownKeyFmt",
                        "Unknown key '{0}'. Available: protocol, lang, {1}",
                        name,
                        string.Join(", ", s_configKeys.Keys)));
                    return 2;
                }

                var val = string.Equals(name, "bypass-ru", StringComparison.OrdinalIgnoreCase)
                    || PlatformServices.Preferences.Get(meta.Key, meta.DefaultBool);
                Console.WriteLine(cmd.IsJson
                    ? $"{{\"{name}\":{val.ToString().ToLowerInvariant()}}}"
                    : $"  {CliAnsiUi.Paint(name, CliAnsiUi.Cyan)} = {(val ? CliAnsiUi.PaintBold("true", CliAnsiUi.Green) : CliAnsiUi.Paint("false", CliAnsiUi.Muted))}");
                return 0;
            }

            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            List<string[]> rows = [];
            var currentProto = ProtocolPipelineRegistry.GetPreferredProtocol();
            var currentLang = LocalizationService.CurrentLanguageCode;
            map["protocol"] = currentProto;
            map["lang"] = currentLang;
            rows.Add(
            [
                CliAnsiUi.PaintBold("protocol", CliAnsiUi.Cyan),
                CliAnsiUi.PaintBold(currentProto, CliAnsiUi.Green)
            ]);
            rows.Add(
            [
                CliAnsiUi.PaintBold("lang", CliAnsiUi.Cyan),
                CliAnsiUi.PaintBold(currentLang, CliAnsiUi.Green)
            ]);
            foreach (var (name, meta) in s_configKeys)
            {
                var val = string.Equals(name, "bypass-ru", StringComparison.OrdinalIgnoreCase)
                    || PlatformServices.Preferences.Get(meta.Key, meta.DefaultBool);
                map[name] = val.ToString().ToLowerInvariant();
                rows.Add(
                [
                    CliAnsiUi.PaintBold(name, CliAnsiUi.Cyan),
                    val
                        ? CliAnsiUi.PaintBold(LocalizationService.Get("Cli_BoolOn", "● on (true)"), CliAnsiUi.Green)
                        : CliAnsiUi.Paint(LocalizationService.Get("Cli_BoolOff", "○ off (false)"), CliAnsiUi.Muted)
                ]);
            }

            if (cmd.IsJson)
            {
                Console.WriteLine(JsonSerializer.Serialize(map, CliJsonContext.Default.DictionaryStringString));
            }
            else
            {
                CliAnsiUi.RenderTable(
                    [LocalizationService.Get("Cli_ColParam", "PARAMETER"), LocalizationService.Get("Cli_ColValue", "VALUE")],
                    rows);
            }

            return 0;
        }

        if (action == "set" && cmd.PositionalArgs.Count >= 3)
        {
            var name = cmd.PositionalArgs[1];
            var rawVal = cmd.PositionalArgs[2];
            if (string.Equals(name, "protocol", StringComparison.OrdinalIgnoreCase))
            {
                if (!ProtocolPipelineRegistry.TryParsePreferredProtocol(rawVal, out var normalizedProto))
                {
                    CliAnsiUi.PrintError(LocalizationService.Format("Cli_UnknownProtoFmt", "Unknown protocol '{0}'. Available: auto, stream, ws, xhttp, reality", rawVal));
                    return 2;
                }

                _ = ProtocolPipelineRegistry.SetPreferredProtocol(normalizedProto);
                CliAnsiUi.PrintSuccess($"protocol = {normalizedProto}");
                return 0;
            }

            if (string.Equals(name, "lang", StringComparison.OrdinalIgnoreCase))
            {
                if (!LocalizationService.SetLanguage(rawVal))
                {
                    var supportedCodes = string.Join(", ",
                        LocalizationService.SupportedLanguages
                            .Where(static l => l.Code != LocalizationService.AutoLanguageCode)
                            .Select(static l => l.Code));
                    CliAnsiUi.PrintError(LocalizationService.Format("Cli_UnknownLangFmt", "Unknown language '{0}'. Available: auto, {1}", rawVal, supportedCodes));
                    return 2;
                }

                CliAnsiUi.PrintSuccess($"lang = {LocalizationService.CurrentLanguageCode}");
                return 0;
            }

            if (!s_configKeys.TryGetValue(name, out var meta))
            {
                CliAnsiUi.PrintError(LocalizationService.Format(
                    "Cli_UnknownKeyFmt",
                    "Unknown key '{0}'. Available: protocol, lang, {1}",
                    name,
                    string.Join(", ", s_configKeys.Keys)));
                return 2;
            }

            if (!TryParseBool(rawVal, out var parsedBool))
            {
                CliAnsiUi.PrintError(LocalizationService.Format("Cli_ExpectedBoolFmt", "Expected true/false (or on/off, 1/0), got: '{0}'.", rawVal));
                return 2;
            }

            if (string.Equals(name, "bypass-ru", StringComparison.OrdinalIgnoreCase))
            {
                PlatformServices.Preferences.Set(meta.Key, true);
                if (!parsedBool)
                {
                    CliAnsiUi.PrintWarn(LocalizationService.Get("Cli_BypassRuLockedWarn", "'bypass-ru' is locked on to protect IP addresses from blocking."));
                }
                else
                {
                    CliAnsiUi.PrintSuccess(LocalizationService.Get("Cli_BypassRuEnabled", "bypass-ru = true (mandatory RU bypass)"));
                }

                return 0;
            }

            if (string.Equals(name, "force-websocket", StringComparison.OrdinalIgnoreCase))
            {
                _ = ProtocolPipelineRegistry.SetPreferredProtocol(parsedBool ? "OBXODKA-WS" : ProtocolPipelineRegistry.AutoProtocolId);
            }
            else
            {
                PlatformServices.Preferences.Set(meta.Key, parsedBool);
            }

            CliAnsiUi.PrintSuccess($"{name} = {parsedBool.ToString().ToLowerInvariant()}");
            return 0;
        }

        CliAnsiUi.PrintError(LocalizationService.Get("Cli_ConfigUsage", "Usage: obx config get [key] | obx config set <key> <value>"));
        return 2;
    }

    //управление правилами раздельного туннелирования
    private static int HandleSplit(CliParsedCommand cmd)
    {
        var action = cmd.PositionalArgs.Count > 0 ? cmd.PositionalArgs[0].ToLowerInvariant() : "list";
        var rules = LoadSplitRules();

        if (action == "list")
        {
            if (cmd.IsJson)
            {
                Console.WriteLine(JsonSerializer.Serialize(rules, CliJsonContext.Default.ListString));
            }
            else if (rules.Count == 0)
            {
                CliAnsiUi.PrintInfo(LocalizationService.Get("Cli_SplitEmptyInfo", "Split tunnel exclusion list is empty. Add one: obx split add discord.exe"));
            }
            else
            {
                var appLabel = LocalizationService.Get("Cli_SplitTypeApp", "Application");
                var domainLabel = LocalizationService.Get("Cli_SplitTypeDomain", "Domain / IP");
                var rows = rules.Select(r => new[]
                {
                    CliAnsiUi.PaintBold(r, CliAnsiUi.White),
                    r.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                        ? CliAnsiUi.Paint(appLabel, CliAnsiUi.Violet)
                        : CliAnsiUi.Paint(domainLabel, CliAnsiUi.Cyan)
                }).ToList();
                CliAnsiUi.RenderTable(
                    [LocalizationService.Get("Cli_ColRule", "RULE"), LocalizationService.Get("Cli_ColType", "TYPE")],
                    rows);
            }

            return 0;
        }

        if (action == "add" && cmd.PositionalArgs.Count >= 2)
        {
            var entry = cmd.PositionalArgs[1].Trim();
            if (!rules.Contains(entry, StringComparer.OrdinalIgnoreCase))
            {
                rules.Add(entry);
                SaveSplitRules(rules);
            }

            CliAnsiUi.PrintSuccess(LocalizationService.Format("Cli_SplitAddedFmt", "Added to exclusions: {0}", entry));
            return 0;
        }

        if (action == "remove" && cmd.PositionalArgs.Count >= 2)
        {
            var entry = cmd.PositionalArgs[1].Trim();
            var removed = rules.RemoveAll(r => string.Equals(r, entry, StringComparison.OrdinalIgnoreCase)) > 0;
            if (removed)
            {
                SaveSplitRules(rules);
                CliAnsiUi.PrintSuccess(LocalizationService.Format("Cli_SplitRemovedFmt", "Removed from exclusions: {0}", entry));
            }
            else
            {
                CliAnsiUi.PrintWarn(LocalizationService.Format("Cli_SplitRuleNotFoundFmt", "Rule '{0}' not found.", entry));
            }

            return 0;
        }

        CliAnsiUi.PrintError(LocalizationService.Get("Cli_SplitUsage", "Usage: obx split list | add <domain-or-exe> | remove <domain-or-exe>"));
        return 2;
    }

    //реальная диагностика сети, прав, анти-отравления dns и доступности api
    private async Task<int> HandleDiagAsync(CliParsedCommand cmd, CancellationToken ct)
    {
        async Task<CliDiagOutput> RunDiagCoreAsync()
        {
            var os = RuntimeInformation.OSDescription;
            var (hasPriv, privNote) = CheckTunnelPrivileges();
            string? conflict;
            using (var adapterScope = CreatePlatformAdapter())
            {
                conflict = adapterScope?.Adapter.DetectConflictingVpn();
            }

            string[] resolvedIps = [];
            try
            {
                var ips = await ApiService.ResolveAllHostsAntiPoisonAsync("api.obxodka.one", ct).ConfigureAwait(false);
                resolvedIps = [.. ips.Select(static ip => ip.ToString())];
            }
            catch
            {
                // ignored
            }

            var sw = Stopwatch.StartNew();
            var (apiOk, _, _) = await _apiService.GetServersAsync(ct: ct).ConfigureAwait(false);
            sw.Stop();

            return new CliDiagOutput(os, hasPriv, privNote, apiOk, sw.ElapsedMilliseconds, resolvedIps, SmartMtuEngine.CurrentMtu, conflict);
        }

        var diag = cmd.IsJson
            ? await RunDiagCoreAsync().ConfigureAwait(false)
            : await CliAnsiUi.RunWithSpinnerAsync(LocalizationService.Get("Cli_DiagSpinner", "Diagnosing network, DNS Anti-Poison, and tunnel privileges..."), RunDiagCoreAsync, ct).ConfigureAwait(false);

        if (cmd.IsJson)
        {
            Console.WriteLine(JsonSerializer.Serialize(diag, CliJsonContext.Default.CliDiagOutput));
            return 0;
        }

        var privText = diag.HasTunnelPrivileges
            ? CliAnsiUi.PaintBold($"✔ OK ({diag.TunnelPrivilegeNote})", CliAnsiUi.Green)
            : CliAnsiUi.PaintBold($"✖ {diag.TunnelPrivilegeNote}", CliAnsiUi.Red);
        var apiText = diag.ApiReachable
            ? CliAnsiUi.PaintBold(LocalizationService.Format("UiAv_DiagApiOk", "✔ Reachable ({0} ms)", diag.ApiLatencyMs), CliAnsiUi.Green)
            : CliAnsiUi.PaintBold(LocalizationService.Get("UiAv_DiagApiFail", "✖ Unreachable"), CliAnsiUi.Red);
        var dnsText = diag.ResolvedApiIps.Length > 0
            ? CliAnsiUi.Paint($"✔ {string.Join(", ", diag.ResolvedApiIps)}", CliAnsiUi.Green)
            : CliAnsiUi.Paint($"✖ {LocalizationService.Get("UiAv_DiagDnsUnresolved", "failed to resolve")}", CliAnsiUi.Red);
        var conflictText = string.IsNullOrWhiteSpace(diag.ConflictingVpn)
            ? CliAnsiUi.Paint(LocalizationService.Get("Cli_DiagNoneDetectedCheck", "✔ none detected"), CliAnsiUi.Green)
            : CliAnsiUi.Paint($"▲ {diag.ConflictingVpn}", CliAnsiUi.Amber);

        CliAnsiUi.RenderCard(
            LocalizationService.Get("Cli_DiagCardTitle", "OBXODKA DIAGNOSTICS"),
            [
                (LocalizationService.Get("Cli_SystemLabel", "System"), CliAnsiUi.Paint(diag.Os, CliAnsiUi.White)),
                (LocalizationService.Get("Cli_TunnelPrivLabel", "Tunnel privileges"), privText),
                ("API Obxodka", apiText),
                ("DNS Anti-Poison", dnsText),
                ("Smart MTU", CliAnsiUi.PaintBold(LocalizationService.Format("Cli_BytesUnitFmt", "{0} bytes", diag.CurrentMtu), CliAnsiUi.Cyan)),
                (LocalizationService.Get("Cli_VpnConflictsLabel", "VPN conflicts"), conflictText)
            ]);
        return 0;
    }

    //установка или вывод постоянного алиаса obx для всех окон powershell / bash / zsh
    private static int HandleAlias(CliParsedCommand cmd)
    {
        var exePath = Environment.ProcessPath ?? Path.Join(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "obxodka.exe" : "obxodka");
        if (OperatingSystem.IsWindows())
        {
            var snippet = $"Set-Alias -Name obx -Value \"{exePath}\"\nSet-Alias -Name obxodka -Value \"{exePath}\"";
            if (cmd.HasFlag("install"))
            {
                var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string[] profiles =
                [
                    Path.Join(docs, "PowerShell", "Microsoft.PowerShell_profile.ps1"),
                    Path.Join(docs, "WindowsPowerShell", "Microsoft.PowerShell_profile.ps1")
                ];

                foreach (var profile in profiles)
                {
                    var dir = Path.GetDirectoryName(profile);
                    if (!string.IsNullOrWhiteSpace(dir))
                    {
                        _ = Directory.CreateDirectory(dir);
                    }

                    var existing = File.Exists(profile) ? File.ReadAllText(profile) : string.Empty;
                    if (!existing.Contains("Set-Alias -Name obx ", StringComparison.OrdinalIgnoreCase))
                    {
                        File.AppendAllText(profile, $"\n# Obxodka CLI\n{snippet}\n", new UTF8Encoding(false));
                    }
                }

                CliAnsiUi.PrintSuccess(LocalizationService.Get("Cli_AliasInstalled", "Aliases 'obx' and 'obxodka' added to PowerShell profile (normal and admin windows)."));
                CliAnsiUi.PrintInfo(LocalizationService.Get("Cli_ReloadShellHint", "Reopen the terminal or run: . $PROFILE"));
                return 0;
            }

            CliAnsiUi.RenderCard(
                LocalizationService.Get("Cli_AliasCardTitle", "PERMANENT ALIAS OBX (POWERSHELL)"),
                [
                    (LocalizationService.Get("Cli_AutoInstallLabel", "Auto install"), CliAnsiUi.PaintBold("obx alias --install", CliAnsiUi.Cyan)),
                    (LocalizationService.Get("Cli_ManualLabel", "Or manually"), CliAnsiUi.Paint(snippet.Replace("\n", " ; ", StringComparison.Ordinal), CliAnsiUi.Muted))
                ]);
            return 0;
        }

        Console.WriteLine($"alias obx='{exePath}'");
        Console.WriteLine($"alias obxodka='{exePath}'");
        return 0;
    }

    //выдача скрипта автодополнения оболочки
    private static int HandleCompletion(CliParsedCommand cmd)
    {
        var shell = cmd.PositionalArgs.Count > 0 ? cmd.PositionalArgs[0] : string.Empty;
        var script = CliCompletionGenerator.Generate(shell);
        if (script is null)
        {
            CliAnsiUi.PrintError(LocalizationService.Get("Cli_CompletionUsage", "Specify shell: obx completion powershell | bash | zsh"));
            return 2;
        }

        Console.WriteLine(script);
        return 0;
    }

    private static void ApplyConnectFlagsToPreferences(CliParsedCommand cmd)
    {
        if (cmd.HasFlag("kill-switch"))
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.KillSwitch, true);
        }
        else if (cmd.HasFlag("no-kill-switch"))
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.KillSwitch, false);
        }

        if (cmd.HasFlag("adblock"))
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.UseAdblockDns, true);
        }
        else if (cmd.HasFlag("no-adblock"))
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.UseAdblockDns, false);
        }

        if (cmd.HasFlag("block-ipv6"))
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.BlockIpv6, true);
        }

        var mtuRaw = cmd.GetOption("mtu");
        if (!string.IsNullOrWhiteSpace(mtuRaw) && int.TryParse(mtuRaw, CultureInfo.InvariantCulture, out var mtuVal))
        {
            SmartMtuEngine.CurrentMtu = SmartMtuEngine.ClampMtu(mtuVal);
        }
    }

    private static VpnServerDto? SelectServer(List<VpnServerDto> servers, string? query) =>
        string.IsNullOrWhiteSpace(query)
            ? servers.FirstOrDefault(static s => s.IsOnline) ?? servers[0]
            : servers.FirstOrDefault(s =>
                string.Equals(BuildServerSlug(s), query, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.Ip, query, StringComparison.OrdinalIgnoreCase) ||
                s.Location.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                ServerLocationFormatter.Format(s).Contains(query, StringComparison.OrdinalIgnoreCase));

    private static async Task<int?> MeasureTcpPingMsAsync(string ip, int port, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(1500));
        using var client = new TcpClient();
        var sw = Stopwatch.StartNew();
        try
        {
            await client.ConnectAsync(ip, port, timeoutCts.Token).ConfigureAwait(false);
            sw.Stop();
            return (int)sw.ElapsedMilliseconds;
        }
        catch
        {
            return null;
        }
    }

    private static (bool HasPrivileges, string Note) CheckTunnelPrivileges()
    {
        if (OperatingSystem.IsWindows())
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            var isAdmin = principal.IsInRole(WindowsBuiltInRole.Administrator);
            return (isAdmin, isAdmin
                ? LocalizationService.Get("UiAv_PrivWinAdmin", "Administrator (Wintun)")
                : LocalizationService.Get("Cli_PrivNeedAdmin", "Run as administrator required"));
        }

        if (OperatingSystem.IsLinux())
        {
            var hasNetAdmin = LinuxTunNative.HasNetAdminPrivilege();
            var hasTun = File.Exists(LinuxTunNative.TunDevicePath);
            return (hasNetAdmin && hasTun, hasNetAdmin && hasTun
                ? "root + /dev/net/tun"
                : LocalizationService.Get("Cli_PrivNeedSudoTun", "Requires sudo (root) and /dev/net/tun"));
        }

        return (false, LocalizationService.Get("UiAv_PrivOsUnsupported", "OS is not supported."));
    }

    private static AdapterScope? CreatePlatformAdapter()
    {
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
        {
            WindowsVpnService.SyncSplitTunnelPolicy = SyncWindowsSplitPolicyFromCli;
            var svc = new WindowsVpnService();
            return new AdapterScope(svc, svc);
        }

        if (OperatingSystem.IsLinux())
        {
            var svc = new LinuxVpnService();
            return new AdapterScope(svc, svc);
        }

        return null;
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows10.0.19041.0")]
    private static void SyncWindowsSplitPolicyFromCli()
    {
        var rules = LoadSplitRules();
        var policy = WindowsSplitTunnelEngine.Policy;
        policy.Enabled = true;
        policy.BypassRuGov = true;
        policy.BypassRuBanks = true;
        policy.BypassRuMedia = true;
        policy.BypassRuMarketplaces = true;
        policy.BypassAllRuTlds = true;
        var apps = rules.Where(static r => r.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).ToList();
        var domains = rules.Where(static r => !r.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).ToList();
        policy.SetBypassedExecutables(apps);
        policy.SetCustomRules(domains);
    }

    private static List<string> LoadSplitRules()
    {
        try
        {
            if (File.Exists(CliStoragePaths.SplitRulesPath))
            {
                var json = File.ReadAllText(CliStoragePaths.SplitRulesPath);
                return JsonSerializer.Deserialize(json, CliJsonContext.Default.ListString) ?? [];
            }
        }
        catch
        {
            // ignored
        }

        return [];
    }

    private static void SaveSplitRules(List<string> rules)
    {
        var json = JsonSerializer.Serialize(rules, CliJsonContext.Default.ListString);
        File.WriteAllText(CliStoragePaths.SplitRulesPath, json, new UTF8Encoding(false));
    }

    private static bool TryParseBool(string raw, out bool result)
    {
        switch (raw.Trim().ToLowerInvariant())
        {
            case "true" or "1" or "on" or "yes":
                result = true;
                return true;
            case "false" or "0" or "off" or "no":
                result = false;
                return true;
            default:
                result = false;
                return false;
        }
    }

    private static string GetVersionString() =>
        typeof(CliApp).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

    private static int PrintVersion()
    {
        Console.WriteLine($"  {CliAnsiUi.PaintBold("obxodka CLI", CliAnsiUi.Cyan)} v{GetVersionString()} {CliAnsiUi.Paint($"({RuntimeInformation.RuntimeIdentifier})", CliAnsiUi.Muted)}");
        return 0;
    }

    private static int PrintUnknownCommand(string command)
    {
        CliAnsiUi.PrintError(LocalizationService.Format("Cli_UnknownCmdFmt", "Unknown command: '{0}'. Run 'obx --help' for help.", command));
        return 2;
    }

    private static void PrintHelp()
    {
        CliAnsiUi.PrintBanner(GetVersionString());
        CliAnsiUi.RenderTable(
            [
                LocalizationService.Get("Cli_ColCommand", "COMMAND"),
                LocalizationService.Get("Cli_ColAlias", "ALIAS"),
                LocalizationService.Get("Cli_ColDescription", "DESCRIPTION")
            ],
            [
                [CliAnsiUi.PaintBold("login [--email] [--code]", CliAnsiUi.Cyan), CliAnsiUi.Paint("auth", CliAnsiUi.Violet), LocalizationService.Get("Cli_HelpLogin", "Sign in via email")],
                [CliAnsiUi.PaintBold("logout", CliAnsiUi.Cyan), "—", LocalizationService.Get("Cli_HelpLogout", "Sign out and clear tokens")],
                [CliAnsiUi.PaintBold("whoami [--json]", CliAnsiUi.Cyan), "—", LocalizationService.Get("Cli_HelpWhoami", "Show account & balance")],
                [CliAnsiUi.PaintBold("servers [--ping] [--json]", CliAnsiUi.Cyan), CliAnsiUi.Paint("ls", CliAnsiUi.Violet), LocalizationService.Get("Cli_HelpServers", "Server list and ping test")],
                [CliAnsiUi.PaintBold("connect [id] [options]", CliAnsiUi.Cyan), CliAnsiUi.Paint("start", CliAnsiUi.Violet), LocalizationService.Get("Cli_HelpConnect", "Connect to VPN + live TUI")],
                [CliAnsiUi.PaintBold("disconnect", CliAnsiUi.Cyan), CliAnsiUi.Paint("stop", CliAnsiUi.Violet), LocalizationService.Get("Cli_HelpDisconnect", "Disconnect active tunnel")],
                [CliAnsiUi.PaintBold("status [--watch] [--json]", CliAnsiUi.Cyan), CliAnsiUi.Paint("st", CliAnsiUi.Violet), LocalizationService.Get("Cli_HelpStatus", "Tunnel status & graphs")],
                [CliAnsiUi.PaintBold("config get | set <k> <v>", CliAnsiUi.Cyan), "—", LocalizationService.Get("Cli_HelpConfig", "Settings (lang, kill-switch, adblock...)")],
                [CliAnsiUi.PaintBold("split list | add | remove", CliAnsiUi.Cyan), "—", LocalizationService.Get("Cli_HelpSplit", "Split-tunneling rules")],
                [CliAnsiUi.PaintBold("diag [--json]", CliAnsiUi.Cyan), "—", LocalizationService.Get("Cli_HelpDiag", "Privileges, DNS & API diagnostics")],
                [CliAnsiUi.PaintBold("alias [--install]", CliAnsiUi.Cyan), "—", LocalizationService.Get("Cli_HelpAlias", "Install permanent 'obx' alias")],
                [CliAnsiUi.PaintBold("completion powershell|bash|zsh", CliAnsiUi.Cyan), "—", LocalizationService.Get("Cli_HelpCompletion", "Shell autocomplete script")]
            ]);
        Console.WriteLine();
        CliAnsiUi.PrintInfo(LocalizationService.Format(
            "Cli_ConnectFlagsLabelFmt",
            "Connect flags: {0}",
            CliAnsiUi.Paint("--protocol <auto|ws|xhttp|reality>  --kill-switch  --adblock  --block-ipv6  --mtu <n>  --json", CliAnsiUi.White)));
    }

    private sealed class AdapterScope(ITunnelPlatformAdapter adapter, IDisposable? disposable) : IDisposable
    {
        public ITunnelPlatformAdapter Adapter { get; } = adapter;
        public void Dispose() => disposable?.Dispose();
    }

    //гарантированный откат временного переопределения --protocol после завершения сессии connect
    private sealed class ProtocolRestoreScope(string previousProtocol) : IDisposable
    {
        public void Dispose() => _ = ProtocolPipelineRegistry.SetPreferredProtocol(previousProtocol);
    }
}
