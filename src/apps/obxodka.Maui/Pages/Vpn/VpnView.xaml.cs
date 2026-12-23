namespace obxodka.Pages.Vpn;

public sealed partial class VpnView : IDisposable, IAdaptivePage
{
    private static readonly Color s_greenDot = Color.FromArgb("#10B981");
    private static readonly Color s_greenText = Color.FromArgb("#34D399");
    private static readonly Color s_amberDot = Color.FromArgb("#F59E0B");
    private static readonly Color s_redDot = Color.FromArgb("#EF4444");
    private static readonly Color s_grayStroke = Color.FromArgb("#4B5563");
    private static readonly Color s_grayText = Color.FromArgb("#9CA3AF");

    private static readonly Color s_cyanAccent = Color.FromArgb("#00E5FF");
    private static readonly Color s_redBg = Color.FromArgb("#1AFF0000");
    private static readonly string[] s_errorSeparators = ["\r\n", "\n", "Status(", "Detail="];

    private static readonly SKColor s_skPurple = SKColor.Parse("#7C3AED");
    private static readonly SKColor s_skCyan = SKColor.Parse("#00E5FF");
    private static readonly SKColor s_skGraphUp = SKColor.Parse("#9F6FF0");
    private static readonly SKColor s_skGraphDown = SKColor.Parse("#00E5FF");
    private static readonly SKColor s_skGridDash = new(255, 255, 255, 14);

    private static readonly SKPaint s_skGridPaint = new()
    {
        Color = s_skGridDash,
        StrokeWidth = 1f,
        PathEffect = SKPathEffect.CreateDash([4f, 4f], 0),
        IsAntialias = true,
        Style = SKPaintStyle.Stroke
    };

    private WeakReference<MainPage>? _parentRef;
    private MainPage? ParentPage => _parentRef is not null && _parentRef.TryGetTarget(out var target) ? target : null;
    private IVpnService _vpnService = null!;
    private ApiService _apiService = null!;
    private bool _isBusy;
    private bool _isErrorState;
    private bool _showIpV6;
    private string? _lastErrorMessage;
    private VpnServerDto? _selectedServer;
    private List<VpnServerDto> _cachedServers = [];
    private readonly ConcurrentDictionary<string, long> _serverPings = new(StringComparer.OrdinalIgnoreCase);
    private readonly Stopwatch _loaderStopwatch = new();
#if WINDOWS
    private bool _loaderVsyncActive;
    private long _loaderLastVsyncTicks;
    private bool _graphVsyncActive;
    private long _graphLastVsyncTicks;
#else
    private IDispatcherTimer? _loaderTimer;
    private IDispatcherTimer? _graphAnimTimer;
#endif
    private double _targetSpeedUp, _targetSpeedDown;
    private double _smoothSpeedUp, _smoothSpeedDown;
    private double _smoothMaxSpeed = 1024.0;
    private float _pulsePhase;
    private float _lastGraphTickTime;
    private float _lastSampleTime;

    private readonly SKPaint _polyGlowPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 3.5f,
        MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8f)
    };

    private readonly SKPaint _polyCorePaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 1.6f
    };

    private readonly SKPaint _crystalAmbientPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Fill,
        MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 26f)
    };

    private readonly SKPaint _reactorSparkPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Fill
    };

    private readonly SKPaint _reactorSparkGlowPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Fill,
        MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6f)
    };

    private readonly SKPaint _reactorTrackPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 1.5f
    };

    private readonly SKPaint _shockwavePaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke
    };

    private readonly SKPaint _auraPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Fill
    };

    private readonly SKPaint _customButtonBitmapPaint = new()
    {
        IsAntialias = true
    };

    private float _shockwaveProgress = -1f;
    private bool _shockwaveIsConnect;
    private float _loaderAngle;
    private float _loaderScale = 1f;
    private float _loaderOpacity;
    private float _auraOpacity;
    private bool _loaderShouldRun;
    private bool _auraPulseActive;
    private bool _isTabVisible = true;
    private bool _disposed;
    private int _vpnUiStateGeneration;
    private float _reactorTransitionFactor;
    private float _errorTransitionFactor;
    private readonly SKPath?[] _cachedCrystalPolys = new SKPath?[5];
    private SKPath? _cachedRuneHexPoly;
    private SKPath? _cachedRuneTriPoly;
    private float _cachedPolyRadius = -1f;

    private static readonly (float speed, float delay, float ox, float oy, float size, int sides)[] s_polyConfigs =
    [
        (1.0f, 0f, 0.5f, 0.5f, 0.76f, 5),
        (-1.0f, 0f, 0.5f, 0.5f, 0.66f, 6),
        (1.5f, 60f, 0.5f, 0.6f, 0.56f, 5),
        (-1.5f, -60f, 0.4f, 0.4f, 0.46f, 4),
        (2.0f, 120f, 0.6f, 0.4f, 0.38f, 6)
    ];

    private readonly SKPaint _graphStrokeUpPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 2.5f,
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round
    };

    private readonly SKPaint _graphStrokeDownPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 2.5f,
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round
    };

    private readonly SKPaint _graphFillPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Fill
    };

    private readonly SKPaint _graphDotGlowPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Fill
    };

    private readonly SKPaint _graphDotSolidPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Fill
    };

    private readonly List<SKPoint> _graphPointsBuffer = [with(256)];
    private readonly List<GraphSample> _graphSamplesSnapshot = [with(256)];
    private readonly SKPathBuilder _graphStrokeBuilder = new();
    private readonly SKPathBuilder _graphFillBuilder = new();
    private SKShader? _cachedAuraShader;
    private float _lastAuraCx, _lastAuraCy, _lastAuraR, _lastAuraGlow;
    private SKColor _lastAuraColor, _lastAuraBloomColor;
    private byte _lastAuraBaseAlpha, _lastAuraMidAlpha;
    private SKShader? _cachedGraphUpFillShader;
    private SKShader? _cachedGraphDownFillShader;
    private float _lastGraphH;
    private SKColor _lastGraphUpColor, _lastGraphDownColor;

    private readonly struct GraphSample(float time, float speedUp, float speedDown)
    {
        public readonly float Time = time;
        public readonly float SpeedUp = speedUp;
        public readonly float SpeedDown = speedDown;
    }

    private readonly List<GraphSample> _graphSamples = [];
    private readonly Stopwatch _graphStopwatch = new();
    private const float TimeWindowSeconds = 8.0f;
    private long _lastBytesSent, _lastBytesReceived;
    private DateTime _lastTrafficUpdate = DateTime.Now;

    private string? _buttonImageIdlePath;
    private string? _buttonImageConnectingPath;
    private string? _buttonImageActivePath;
    private string? _buttonImageErrorPath;
    private string? _activeCardFramePath;

    private ButtonAnimatedClip? _buttonAnimatedIdle;
    private ButtonAnimatedClip? _buttonAnimatedConnecting;
    private ButtonAnimatedClip? _buttonAnimatedActive;
    private ButtonAnimatedClip? _buttonAnimatedError;
    private ButtonAnimatedClip? _buttonAnimatedCurrent;
    private ButtonAnimatedClip? _buttonAnimatedPrev;
    private float _buttonTransitionProgress = 1f;
    private readonly Stopwatch _buttonAnimStopwatch = new();
    private long _lastButtonAnimTicks;
#if WINDOWS
    private bool _buttonVsyncActive;
    private long _buttonLastVsyncTicks;
#else
    private IDispatcherTimer? _buttonAnimationTimer;
#endif
    private CancellationTokenSource? _buttonAnimCts;
    private bool _isWindowVisible = true;

    public VpnView()
    {
        InitializeComponent();
        Loaded += (_, _) => OnTabVisibilityChanged(IsVisible);
        Unloaded += (_, _) => OnTabVisibilityChanged(false);
    }

    //инициализация сервисов и подписка на события туннеля
    public void Initialize(MainPage parent, IVpnService vpnService, ApiService apiService)
    {
        _parentRef = new WeakReference<MainPage>(parent);
        _vpnService = vpnService;
        _apiService = apiService;

        UpdateActiveNode();
        LoadSavedServerSelection();
        _ = RefreshServerListAsync();

        SubscribeEvents();
        SyncFromLiveVpnState();
    }

    //мгновенная ssot-синхронизация интерфейса с живым состоянием туннеля при открытии окна после фонового пуска
    public void SyncFromLiveVpnState()
    {
        if (_disposed || _vpnService is null)
        {
            return;
        }

        var liveState = _vpnService.CurrentState;
        if (liveState == AppVpnState.Disconnected && OctopusEngine.Current.IsConnected)
        {
            liveState = AppVpnState.Connected;
        }

        if (liveState != AppVpnState.Disconnected)
        {
            HandleAppVpnStateChanged(liveState);
        }
    }

    //подписка на события состояния vpn и сетевого ядра
    public void SubscribeEvents()
    {
        _vpnService.OnStateChanged -= HandleAppVpnStateChanged;
        _vpnService.OnErrorOccurred -= HandleVpnError;
        _vpnService.OnLogUpdated -= HandleVpnLog;
        OctopusEngine.Current.OnPingUpdated -= HandlePingUpdated;
        OctopusEngine.Current.OnProtocolChanged -= HandleProtocolChanged;

        _vpnService.OnStateChanged += HandleAppVpnStateChanged;
        _vpnService.OnErrorOccurred += HandleVpnError;
        _vpnService.OnLogUpdated += HandleVpnLog;
        OctopusEngine.Current.OnPingUpdated += HandlePingUpdated;
        OctopusEngine.Current.OnProtocolChanged += HandleProtocolChanged;

        OctopusEngine.Current.OnTrafficUpdated -= OnTrafficUpdated;
        OctopusEngine.Current.OnTrafficUpdated += OnTrafficUpdated;

        PlatformServices.Notification.ReconnectRequested -= HandleNotificationReconnect;
        PlatformServices.Notification.ReconnectRequested += HandleNotificationReconnect;

        LocalizationService.LanguageChanged -= HandleLanguageChanged;
        LocalizationService.LanguageChanged += HandleLanguageChanged;
    }

    private void HandleLanguageChanged() =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_disposed || _vpnService is null)
            {
                return;
            }

            HandleAppVpnStateChanged(_vpnService.CurrentState);
            UpdateSelectedServerDisplay();
            PopulateServerList();
        });

    //отписка от сетевых событий и остановка фоновых таймеров
    public void UnsubscribeEvents()
    {
        _vpnService.OnStateChanged -= HandleAppVpnStateChanged;
        _vpnService.OnErrorOccurred -= HandleVpnError;
        _vpnService.OnLogUpdated -= HandleVpnLog;

        OctopusEngine.Current.OnPingUpdated -= HandlePingUpdated;
        OctopusEngine.Current.OnProtocolChanged -= HandleProtocolChanged;
        OctopusEngine.Current.OnTrafficUpdated -= OnTrafficUpdated;
        PlatformServices.Notification.ReconnectRequested -= HandleNotificationReconnect;
        LocalizationService.LanguageChanged -= HandleLanguageChanged;

        StopLoaderAnimation(false);
        SetAuraActive(false, animate: false);
        StopGraphAnimation();
        DisposeAnimatedButtonResources();
        _ = this.AbortAnimation("ReactorMorph");
        _ = this.AbortAnimation("ErrorMorph");
        _ = this.AbortAnimation("ButtonShockwave");
        _ = this.AbortAnimation("LoaderScale");
        _ = this.AbortAnimation("LoaderFade");
        _ = this.AbortAnimation("AuraFade");
    }

    //освобождение битмапов покадровой анимации и ресурсов skia
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        UnsubscribeEvents();
        DisposePolygonCache();
        _polyGlowPaint.MaskFilter?.Dispose();
        _polyGlowPaint.Dispose();
        _polyCorePaint.Dispose();
        _crystalAmbientPaint.MaskFilter?.Dispose();
        _crystalAmbientPaint.Dispose();
        _reactorSparkPaint.Dispose();
        _reactorSparkGlowPaint.MaskFilter?.Dispose();
        _reactorSparkGlowPaint.Dispose();
        _reactorTrackPaint.Dispose();
        _shockwavePaint.Dispose();
        _auraPaint.Dispose();
        _customButtonBitmapPaint.Dispose();
        _cachedAuraShader?.Dispose();
        _cachedGraphUpFillShader?.Dispose();
        _cachedGraphDownFillShader?.Dispose();
        _graphStrokeBuilder.Dispose();
        _graphFillBuilder.Dispose();
        _graphStrokeUpPaint.Dispose();
        _graphStrokeDownPaint.Dispose();
        _graphFillPaint.Dispose();
        _graphDotGlowPaint.Dispose();
        _graphDotSolidPaint.Dispose();
        _buttonAnimatedCurrent?.Dispose();
        _buttonAnimatedCurrent = null;
        _buttonAnimatedPrev?.Dispose();
        _buttonAnimatedPrev = null;
        _buttonAnimatedIdle?.Dispose();
        _buttonAnimatedIdle = null;
        _buttonAnimatedConnecting?.Dispose();
        _buttonAnimatedConnecting = null;
        _buttonAnimatedActive?.Dispose();
        _buttonAnimatedActive = null;
        _buttonAnimatedError?.Dispose();
        _buttonAnimatedError = null;
        _buttonAnimCts?.Dispose();
        _buttonAnimCts = null;
        _parentRef = null;
        GC.SuppressFinalize(this);
    }

    //анимация плавного появления карточек при входе
    public async Task PlayEntranceAnimationAsync()
    {
        Opacity = 1;
        TranslationY = 0;
        await this.PlayCardsEntranceAsync(35, 240);
    }

    //обновление отображения баланса времени и трафика
    public void UpdateBalanceUi(string timeText, string? trafficText = null)
    {
        TokenAmountLabel.Text = timeText;
        if (trafficText is not null)
        {
            TotalTrafficLabelMain.Text = trafficText;
        }
    }
}
