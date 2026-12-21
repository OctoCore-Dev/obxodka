namespace obxodka.Client.Localization;

//форматирование и локализация названий стран, городов и тегов зеркал vpn-серверов на 18 языков
public static class ServerLocationFormatter
{
    private static readonly FrozenDictionary<string, string> s_countryAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["se"] = "SE", ["sweden"] = "SE", ["швеция"] = "SE",
        ["de"] = "DE", ["germany"] = "DE", ["германия"] = "DE",
        ["nl"] = "NL", ["netherlands"] = "NL", ["holland"] = "NL", ["нидерланды"] = "NL", ["голландия"] = "NL",
        ["fi"] = "FI", ["finland"] = "FI", ["финляндия"] = "FI",
        ["us"] = "US", ["usa"] = "US", ["united states"] = "US", ["сша"] = "US", ["америка"] = "US",
        ["gb"] = "GB", ["uk"] = "GB", ["united kingdom"] = "GB", ["great britain"] = "GB", ["великобритания"] = "GB", ["англия"] = "GB",
        ["fr"] = "FR", ["france"] = "FR", ["франция"] = "FR",
        ["pl"] = "PL", ["poland"] = "PL", ["польша"] = "PL",
        ["ch"] = "CH", ["switzerland"] = "CH", ["швейцария"] = "CH",
        ["at"] = "AT", ["austria"] = "AT", ["австрия"] = "AT",
        ["cz"] = "CZ", ["czechia"] = "CZ", ["czech republic"] = "CZ", ["чехия"] = "CZ",
        ["es"] = "ES", ["spain"] = "ES", ["испания"] = "ES",
        ["it"] = "IT", ["italy"] = "IT", ["италия"] = "IT",
        ["no"] = "NO", ["norway"] = "NO", ["норвегия"] = "NO",
        ["dk"] = "DK", ["denmark"] = "DK", ["дания"] = "DK",
        ["ee"] = "EE", ["estonia"] = "EE", ["эстония"] = "EE",
        ["lv"] = "LV", ["latvia"] = "LV", ["латвия"] = "LV",
        ["lt"] = "LT", ["lithuania"] = "LT", ["литва"] = "LT",
        ["tr"] = "TR", ["turkey"] = "TR", ["türkiye"] = "TR", ["турция"] = "TR",
        ["sg"] = "SG", ["singapore"] = "SG", ["сингапур"] = "SG",
        ["jp"] = "JP", ["japan"] = "JP", ["япония"] = "JP",
        ["ca"] = "CA", ["canada"] = "CA", ["канада"] = "CA",
        ["ae"] = "AE", ["uae"] = "AE", ["united arab emirates"] = "AE", ["оаэ"] = "AE",
        ["kz"] = "KZ", ["kazakhstan"] = "KZ", ["казахстан"] = "KZ",
        ["uz"] = "UZ", ["uzbekistan"] = "UZ", ["узбекистан"] = "UZ",
        ["hk"] = "HK", ["hong kong"] = "HK", ["гонконг"] = "HK"
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenDictionary<string, string> s_cityKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["stockholm"] = "Loc_City_Stockholm", ["стокгольм"] = "Loc_City_Stockholm",
        ["frankfurt"] = "Loc_City_Frankfurt", ["франкфурт"] = "Loc_City_Frankfurt",
        ["berlin"] = "Loc_City_Berlin", ["берлин"] = "Loc_City_Berlin",
        ["munich"] = "Loc_City_Munich", ["мюнхен"] = "Loc_City_Munich",
        ["falkenstein"] = "Loc_City_Falkenstein", ["фалькенштайн"] = "Loc_City_Falkenstein",
        ["nuremberg"] = "Loc_City_Nuremberg", ["нюрнберг"] = "Loc_City_Nuremberg",
        ["amsterdam"] = "Loc_City_Amsterdam", ["амстердам"] = "Loc_City_Amsterdam",
        ["helsinki"] = "Loc_City_Helsinki", ["хельсинки"] = "Loc_City_Helsinki",
        ["london"] = "Loc_City_London", ["лондон"] = "Loc_City_London",
        ["paris"] = "Loc_City_Paris", ["париж"] = "Loc_City_Paris",
        ["warsaw"] = "Loc_City_Warsaw", ["варшава"] = "Loc_City_Warsaw",
        ["zurich"] = "Loc_City_Zurich", ["цюрих"] = "Loc_City_Zurich",
        ["vienna"] = "Loc_City_Vienna", ["вена"] = "Loc_City_Vienna",
        ["prague"] = "Loc_City_Prague", ["прага"] = "Loc_City_Prague",
        ["madrid"] = "Loc_City_Madrid", ["мадрид"] = "Loc_City_Madrid",
        ["milan"] = "Loc_City_Milan", ["милан"] = "Loc_City_Milan",
        ["rome"] = "Loc_City_Rome", ["рим"] = "Loc_City_Rome",
        ["oslo"] = "Loc_City_Oslo", ["осло"] = "Loc_City_Oslo",
        ["copenhagen"] = "Loc_City_Copenhagen", ["копенгаген"] = "Loc_City_Copenhagen",
        ["tallinn"] = "Loc_City_Tallinn", ["таллин"] = "Loc_City_Tallinn", ["таллинн"] = "Loc_City_Tallinn",
        ["riga"] = "Loc_City_Riga", ["рига"] = "Loc_City_Riga",
        ["vilnius"] = "Loc_City_Vilnius", ["вильнюс"] = "Loc_City_Vilnius",
        ["istanbul"] = "Loc_City_Istanbul", ["стамбул"] = "Loc_City_Istanbul",
        ["singapore"] = "Loc_City_Singapore", ["сингапур"] = "Loc_City_Singapore",
        ["tokyo"] = "Loc_City_Tokyo", ["токио"] = "Loc_City_Tokyo",
        ["osaka"] = "Loc_City_Osaka", ["осака"] = "Loc_City_Osaka",
        ["toronto"] = "Loc_City_Toronto", ["торонто"] = "Loc_City_Toronto",
        ["montreal"] = "Loc_City_Montreal", ["монреаль"] = "Loc_City_Montreal",
        ["dubai"] = "Loc_City_Dubai", ["дубай"] = "Loc_City_Dubai",
        ["new york"] = "Loc_City_NewYork", ["нью-йорк"] = "Loc_City_NewYork",
        ["new jersey"] = "Loc_City_NewJersey", ["нью-джерси"] = "Loc_City_NewJersey",
        ["ashburn"] = "Loc_City_Ashburn", ["эшберн"] = "Loc_City_Ashburn",
        ["miami"] = "Loc_City_Miami", ["майами"] = "Loc_City_Miami",
        ["atlanta"] = "Loc_City_Atlanta", ["атланта"] = "Loc_City_Atlanta",
        ["dallas"] = "Loc_City_Dallas", ["даллас"] = "Loc_City_Dallas",
        ["chicago"] = "Loc_City_Chicago", ["чикаго"] = "Loc_City_Chicago",
        ["los angeles"] = "Loc_City_LosAngeles", ["лос-анджелес"] = "Loc_City_LosAngeles",
        ["seattle"] = "Loc_City_Seattle", ["сиэтл"] = "Loc_City_Seattle",
        ["san jose"] = "Loc_City_SanJose", ["сан-хосе"] = "Loc_City_SanJose",
        ["almaty"] = "Loc_City_Almaty", ["алматы"] = "Loc_City_Almaty",
        ["tashkent"] = "Loc_City_Tashkent", ["ташкент"] = "Loc_City_Tashkent",
        ["hong kong"] = "Loc_City_HongKong", ["гонконг"] = "Loc_City_HongKong"
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    //возвращает локализованное отображаемое название сервера
    public static string Format(VpnServerDto server) =>
        Format(server.Location, server.Flag);

    //локализует строку локации формата "Country, City [(Mirrors)]" на активный язык интерфейса
    public static string Format(string? rawLocation, string? countryCode = null)
    {
        if (string.IsNullOrWhiteSpace(rawLocation))
        {
            return ResolveCountryName(countryCode, fallback: null) ?? string.Empty;
        }

        var working = StripMirrorsSuffix(rawLocation.Trim(), out var hasMirrors);
        var commaIndex = working.IndexOf(',');
        string result;

        if (commaIndex >= 0)
        {
            var rawCountry = working[..commaIndex].Trim();
            var rawCity = working[(commaIndex + 1)..].Trim();
            var country = ResolveCountryName(countryCode, rawCountry);
            var city = ResolveCityName(rawCity);

            result = string.IsNullOrEmpty(city)
                ? country ?? rawCountry
                : string.IsNullOrEmpty(country)
                    ? city
                    : $"{country}, {city}";
        }
        else if (s_countryAliases.TryGetValue(working, out var singleCountryIso))
        {
            result = ResolveCountryName(singleCountryIso, working) ?? working;
        }
        else
        {
            var city = ResolveCityName(working);
            var country = ResolveCountryName(countryCode, fallback: null);
            result = string.IsNullOrEmpty(country) || string.Equals(country, city, StringComparison.OrdinalIgnoreCase)
                ? city
                : $"{country}, {city}";
        }

        if (!hasMirrors)
        {
            return result;
        }

        var mirrorsTag = LocalizationService.Get("Loc_MirrorsTag", "Mirrors");
        return string.IsNullOrEmpty(result) ? $"({mirrorsTag})" : $"{result} ({mirrorsTag})";
    }

    private static string StripMirrorsSuffix(string value, out bool hasMirrors)
    {
        hasMirrors = false;
        ReadOnlySpan<string> suffixes = ["(Mirrors)", "(Зеркала)"];
        foreach (var suffix in suffixes)
        {
            if (value.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                hasMirrors = true;
                return value[..^suffix.Length].TrimEnd();
            }
        }

        return value;
    }

    private static string? ResolveCountryName(string? countryCode, string? fallback)
    {
        string? iso = null;
        if (!string.IsNullOrWhiteSpace(countryCode) &&
            s_countryAliases.TryGetValue(countryCode.Trim(), out var fromFlag))
        {
            iso = fromFlag;
        }
        else if (!string.IsNullOrWhiteSpace(fallback) &&
                 s_countryAliases.TryGetValue(fallback.Trim(), out var fromName))
        {
            iso = fromName;
        }

        if (iso is not null)
        {
            var key = $"Loc_Country_{iso}";
            var localized = LocalizationService.Get(key, string.Empty);
            if (!string.IsNullOrEmpty(localized))
            {
                return localized;
            }
        }

        return string.IsNullOrWhiteSpace(fallback) ? null : fallback.Trim();
    }

    private static string ResolveCityName(string rawCity)
    {
        if (string.IsNullOrWhiteSpace(rawCity))
        {
            return string.Empty;
        }

        var trimmed = rawCity.Trim();
        if (s_cityKeys.TryGetValue(trimmed, out var key))
        {
            return LocalizationService.Get(key, trimmed);
        }

        return trimmed;
    }
}
