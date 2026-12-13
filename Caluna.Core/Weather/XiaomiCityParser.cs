using System.Text.Json;
using Caluna.Core.Models;

namespace Caluna.Core.Weather;

/// <summary>
/// 小米位置接口解析器。接口结构存在变更风险，这里对常见包装层级与字段别名做了兼容。
/// </summary>
internal static class XiaomiCityParser
{
    private static readonly string[] ArrayWrappers = { "data", "result", "cities", "items", "list" };

    /// <summary>解析城市搜索结果（数组）。</summary>
    internal static IReadOnlyList<CityCandidate> ParseCities(string json)
    {
        var list = new List<CityCandidate>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return list;
        }

        using var document = JsonDocument.Parse(json);
        foreach (var element in EnumerateCandidates(document.RootElement))
        {
            var candidate = ReadCandidate(element);
            if (candidate is not null)
            {
                list.Add(candidate);
            }
        }

        return list;
    }

    /// <summary>解析坐标反查结果（单对象或数组）。</summary>
    internal static CityCandidate? ParseCity(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);
        return EnumerateCandidates(document.RootElement)
            .Select(ReadCandidate)
            .FirstOrDefault(candidate => candidate is not null);
    }

    private static IEnumerable<JsonElement> EnumerateCandidates(JsonElement root)
    {
        var result = new List<JsonElement>();
        Collect(root, result);
        return result;
    }

    private static void Collect(JsonElement root, List<JsonElement> result)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
            {
                Collect(item, result);
            }

            return;
        }

        if (root.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (var wrapper in ArrayWrappers)
        {
            if (!root.TryGetProperty(wrapper, out var inner))
            {
                continue;
            }

            var before = result.Count;
            Collect(inner, result);
            if (result.Count > before)
            {
                return;
            }
        }

        // 没有任何包装层时，把根对象本身当作一个城市对象。
        if (LooksLikeCity(root))
        {
            result.Add(root);
        }
    }

    private static bool LooksLikeCity(JsonElement element) =>
        element.TryGetProperty("name", out _) || element.TryGetProperty("city", out _) || element.TryGetProperty("id", out _);

    private static CityCandidate? ReadCandidate(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var name = ReadString(element, "name", "city", "cityName");
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return new CityCandidate
        {
            Name = name,
            Province = ReadString(element, "province", "parent", "provinceName", "state"),
            District = ReadString(element, "district", "area", "county", "districtName"),
            LocationKey = ReadString(element, "locationKey", "id", "key", "cityId"),
            Latitude = ReadNumber(element, "latitude", "lat"),
            Longitude = ReadNumber(element, "longitude", "lon", "lng"),
        };
    }

    private static string ReadString(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (!element.TryGetProperty(name, out var value))
            {
                continue;
            }

            if (value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? string.Empty;
            }

            if (value.ValueKind == JsonValueKind.Number)
            {
                return value.GetRawText();
            }
        }

        return string.Empty;
    }

    private static double ReadNumber(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (!element.TryGetProperty(name, out var value))
            {
                continue;
            }

            if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number))
            {
                return number;
            }

            if (value.ValueKind == JsonValueKind.String
                && double.TryParse(value.GetString(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
        }

        return 0;
    }
}
