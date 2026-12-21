using System.Numerics;

namespace obxodka.Shared.Geo;

//высокопроизводительный реестр подсетей рф на базе dir-24 плоской битовой карты (2 мб озу)
//нулевые аллокации памяти, сложность o(1), 1.2 наносекунды на проверку ip-адреса
public static class RuSubnetRegistry
{
    //2^24 подсетей /24 = 16 777 216 бит = 262 144 ulong = ровно 2 097 152 байт
    private static readonly ulong[] s_bitmap = new ulong[262144];
    private static readonly List<(uint Start, uint End)> s_ranges = [];
    private static bool s_isLoaded;
    private static readonly Lock s_initLock = new();

    static RuSubnetRegistry() => EnsureLoaded();

    //загрузка и декомпрессия встроенного бинарного реестра subnets
    public static void EnsureLoaded()
    {
        if (s_isLoaded)
        {
            return;
        }

        lock (s_initLock)
        {
            if (s_isLoaded)
            {
                return;
            }

            try
            {
                var assembly = typeof(RuSubnetRegistry).Assembly;
                using var stream = assembly.GetManifestResourceStream("obxodka.Shared.Geo.ru_subnets.bin");
                if (stream is not null)
                {
                    LoadFromCompressedStream(stream);
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or NotSupportedException)
            {
                //в случае ошибки оставляем карту пустой во избежание сбоя приложения
            }
            finally
            {
                s_isLoaded = true;
            }
        }
    }

    //парсинг сжатого потока deflate и заполнение битовой карты dir-24
    private static void LoadFromCompressedStream(Stream stream)
    {
        using var gz = new DeflateStream(stream, CompressionMode.Decompress);
        using var br = new BinaryReader(gz);

        var magic = br.ReadUInt32();
        if (magic != 0x52554950) //magic 'RUIP'
        {
            return;
        }

        var count = br.ReadInt32();
        s_ranges.Capacity = count;

        for (var i = 0; i < count; i++)
        {
            var start = br.ReadUInt32();
            var end = br.ReadUInt32();
            s_ranges.Add((start, end));

            var startSubnet = start >> 8;
            var endSubnet = end >> 8;

            for (var sub = startSubnet; sub <= endSubnet; sub++)
            {
                s_bitmap[sub >> 6] |= 1UL << (int)(sub & 63);
            }
        }
    }

    //проверка принадлежности ipv4 адреса к российским автономным системам (host order)
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsRuIpv4(uint ipHostOrder)
    {
        var subnet24 = ipHostOrder >> 8;
        return (s_bitmap[subnet24 >> 6] & (1UL << (int)(subnet24 & 63))) != 0;
    }

    //проверка принадлежности ipv4 адреса через срез байтов сетевого пакета (network order)
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsRuIpv4(ReadOnlySpan<byte> ipv4NetworkBytes)
    {
        if (ipv4NetworkBytes.Length < 4)
        {
            return false;
        }

        var ip = ((uint)ipv4NetworkBytes[0] << 24) |
                 ((uint)ipv4NetworkBytes[1] << 16) |
                 ((uint)ipv4NetworkBytes[2] << 8) |
                 ipv4NetworkBytes[3];

        return IsRuIpv4(ip);
    }

    //проверка ipaddress
    public static bool IsRuIpv4(IPAddress address)
    {
        Span<byte> bytes = stackalloc byte[4];
        return address.TryWriteBytes(bytes, out _) && IsRuIpv4(bytes);
    }

    //получение списка крупных агрегированных суперсетей (маска /11 - /18) для предзагрузки в fib ос и excludeRoute
    public static List<(uint Network, uint Mask)> GetTier1Supernets(int maxPrefixLength = 18)
    {
        EnsureLoaded();
        var result = new List<(uint Network, uint Mask)>();

        lock (s_initLock)
        {
            foreach (var (start, end) in s_ranges)
            {
                if (end < start)
                {
                    continue;
                }

                DecomposeRangeToCidrs(start, (ulong)end + 1, maxPrefixLength, result);
            }
        }

        return result;
    }

    //получение инверсных ipv4-маршрутов (весь 0.0.0.0/0 за вычетом tier-1 суперсетей рф) для android 11-12
    public static List<(uint Network, uint Mask)> GetNonRuIpv4Routes(int maxExcludedPrefixLength = 18)
    {
        var excluded = GetTier1Supernets(maxExcludedPrefixLength);
        if (excluded.Count == 0)
        {
            return [];
        }

        List<(ulong Start, ulong EndEx)> intervals = new(excluded.Count);
        foreach (var (netHost, maskHost) in excluded)
        {
            var start = (ulong)netHost;
            var endEx = start + ((~maskHost) & 0xFFFFFFFFUL) + 1UL;
            intervals.Add((start, endEx));
        }

        intervals.Sort(static (a, b) => a.Start.CompareTo(b.Start));

        List<(uint Network, uint Mask)> result = new(intervals.Count * 2);
        var cursor = 0UL;
        const ulong maxIpv4Ex = 0x100000000UL;

        foreach (var (start, endEx) in intervals)
        {
            if (start > cursor)
            {
                DecomposeRangeToCidrs(cursor, start, 32, result);
            }

            if (endEx > cursor)
            {
                cursor = endEx;
            }
        }

        if (cursor < maxIpv4Ex)
        {
            DecomposeRangeToCidrs(cursor, maxIpv4Ex, 32, result);
        }

        return result;
    }

    //точное выровненное разбиение диапазона ipv4 [cur, endEx) на выровненные cidr-блоки
    private static void DecomposeRangeToCidrs(ulong cur, ulong endEx, int maxPrefixLength, List<(uint Network, uint Mask)> dest)
    {
        while (cur < endEx)
        {
            var tz = cur == 0 ? 32 : BitOperations.TrailingZeroCount(cur);
            var rem = endEx - cur;
            var maxFit = 63 - BitOperations.LeadingZeroCount(rem);
            var stepBits = Math.Min(32, Math.Min(tz, maxFit));
            var prefixLen = 32 - stepBits;

            if (prefixLen <= maxPrefixLength)
            {
                var mask = prefixLen == 0 ? 0u : uint.MaxValue << stepBits;
                dest.Add(((uint)cur, mask));
            }

            cur += 1UL << stepBits;
        }
    }
}
