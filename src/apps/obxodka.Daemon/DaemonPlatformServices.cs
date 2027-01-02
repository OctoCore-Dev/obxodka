using System.Globalization;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using obxodka.Client.Models;
using obxodka.Client.Platforms;
using obxodka.Services;

namespace obxodka.Daemon;

// минимальное in-memory хранилище настроек демона, синхронизируемое из запроса клиента
internal sealed class DaemonPreferencesService : IPreferencesService
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, string> _data = new(StringComparer.Ordinal);

    public T Get<T>(string key, T defaultValue = default!)
    {
        lock (_lock)
        {
            if (!_data.TryGetValue(key, out var raw))
            {
                return defaultValue;
            }

            if (raw is T stringVal)
            {
                return stringVal;
            }

            var t = typeof(T);
            if (t == typeof(bool) && bool.TryParse(raw, out var b))
            {
                return (T)(object)b;
            }

            if (t == typeof(int) && int.TryParse(raw, CultureInfo.InvariantCulture, out var i))
            {
                return (T)(object)i;
            }

            if (t == typeof(long) && long.TryParse(raw, CultureInfo.InvariantCulture, out var l))
            {
                return (T)(object)l;
            }

            if (t == typeof(double) && double.TryParse(raw, CultureInfo.InvariantCulture, out var d))
            {
                return (T)(object)d;
            }

            return defaultValue;
        }
    }

    public void Set<T>(string key, T value)
    {
        lock (_lock)
        {
            _data[key] = value switch
            {
                null => string.Empty,
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty
            };
        }
    }

    public bool ContainsKey(string key)
    {
        lock (_lock)
        {
            return _data.ContainsKey(key);
        }
    }

    public void Remove(string key)
    {
        lock (_lock)
        {
            _ = _data.Remove(key);
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _data.Clear();
        }
    }
}

internal sealed class DaemonSecureStorageService : ISecureStorageService
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, string> _data = new(StringComparer.Ordinal);

    public Task<string?> GetAsync(string key)
    {
        lock (_lock)
        {
            return Task.FromResult(_data.GetValueOrDefault(key));
        }
    }

    public Task SetAsync(string key, string value)
    {
        lock (_lock)
        {
            _data[key] = value;
            return Task.CompletedTask;
        }
    }

    public bool Remove(string key)
    {
        lock (_lock)
        {
            return _data.Remove(key);
        }
    }

    public void RemoveAll()
    {
        lock (_lock)
        {
            _data.Clear();
        }
    }
}

internal sealed class DaemonConnectivityService : IConnectivityService, IDisposable
{
    private EventHandler<AppConnectivityChangedEventArgs>? _changed;
    private int _disposed;

    public DaemonConnectivityService()
    {
        NetworkChange.NetworkAddressChanged += OnNetworkChanged;
        NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
    }

    public AppNetworkAccess NetworkAccess =>
        NetworkInterface.GetIsNetworkAvailable() ? AppNetworkAccess.Internet : AppNetworkAccess.None;

    public event EventHandler<AppConnectivityChangedEventArgs>? ConnectivityChanged
    {
        add => _changed += value;
        remove => _changed -= value;
    }

    public Task<AppConnectionProfile> GetConnectionProfileAsync() =>
        Task.FromResult(new AppConnectionProfile(NetworkConnectionType.Ethernet, NetworkAccess));

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
        NetworkChange.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
    }

    private void OnNetworkChanged(object? sender, EventArgs e) => Notify();
    private void OnNetworkAvailabilityChanged(object? sender, NetworkAvailabilityEventArgs e) => Notify();

    private void Notify()
    {
        var access = NetworkAccess;
        _changed?.Invoke(this, new AppConnectivityChangedEventArgs(access, [new AppConnectionProfile(NetworkConnectionType.Ethernet, access)]));
    }
}

internal sealed class DaemonMainThreadService : IMainThreadService
{
    public bool IsMainThread => true;
    public void BeginInvokeOnMainThread(Action action) => action();
    public Task InvokeOnMainThreadAsync(Action action)
    {
        action();
        return Task.CompletedTask;
    }

    public Task<T> InvokeOnMainThreadAsync<T>(Func<Task<T>> func) => func();
}

internal sealed class DaemonDeviceInfoService : IDeviceInfoService
{
    private static readonly string s_deviceId = Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes($"{Environment.MachineName}|{RuntimeInformation.OSArchitecture}|obxodkad")));

    public string DeviceId => s_deviceId;
    public string Model => Environment.MachineName;
    public string Manufacturer => "Linux";
    public string Name => $"{Environment.MachineName} (obxodkad)";
    public string VersionString => Environment.OSVersion.VersionString;
    public string Platform => "Linux";
    public AppDeviceIdiom Idiom => AppDeviceIdiom.Desktop;
    public AppDeviceType DeviceType => AppDeviceType.Physical;
}
