using System.Globalization;
using System.Text.Json;
using Caluna.Core.Models;

namespace Caluna.Core.Weather;

/// <summary>
/// 解析小米天气接口（wtr-v3/weather/all）返回的 JSON。
/// 解析过程对字段缺失、类型变化保持宽容，尽量返回可用的数据。
/// </summary>
internal static class XiaomiWeatherParser
{
    internal static WeatherSnapshot Parse(string json, WeatherLocation requested, DateTimeOffset fetchedAt)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip,
        });
        var root = document.RootElement;

        var location = ReadLocation(root, requested);
        var current = ReadCurrent(root, requested, fetchedAt);
        var daily = ReadDaily(root, fetchedAt);
        var hourly = ReadHourly(root, fetchedAt);

        return new WeatherSnapshot
        {
            Location = location,
            Current = current,
            Daily = daily,
            Hourly = hourly,
            UpdatedAt = fetchedAt,
            IsFromCache = false,
            Error = null,
        };
    }

    private static WeatherLocation ReadLocation(JsonElement root, WeatherLocation requested)
    {
        if (!root.TryGetProperty("location", out var element) || element.ValueKind != JsonValueKind.Object)
        {
            return requested;
        }

        var name = Text(element, "name") ?? Text(element, "city") ?? requested.Name;
        var latitude = Number(element, "latitude") ?? requested.Latitude;
        var longitude = Number(element, "longitude") ?? requested.Longitude;
        return requested with
        {
            Name = string.IsNullOrWhiteSpace(name) ? requested.Name : name,
            Latitude = latitude,
            Longitude = longitude,
        };
    }

    private static CurrentWeather? ReadCurrent(JsonElement root, WeatherLocation requested, DateTimeOffset fetchedAt)
    {
        if (!root.TryGetProperty("current", out var current) || current.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var rawText = Text(current, "weather") ?? string.Empty;
        var text = WeatherConditionMapper.Describe(rawText);
        var (windDirection, windScale, windSpeed) = ReadWind(current.TryGetProperty("wind", out var wind) ? wind : default);
        var aqi = (int)Math.Round(Number(current, "aqi") ?? ReadRootAqi(root) ?? -1);
        var (sunRise, sunSet) = ReadSunTimes(root, current, 0);

        return new CurrentWeather
        {
            Temperature = Number(current, "temp") ?? Number(current, "temperature") ?? 0,
            FeelsLike = Number(current, "feelsLike") ?? Number(current, "feels_like") ?? double.NaN,
            Humidity = (int)Math.Round(Number(current, "humidity") ?? 0),
            Text = text,
            Kind = WeatherConditionMapper.Map(text),
            WindDirection = windDirection,
            WindScale = windScale,
            WindSpeedKmh = windSpeed,
            Aqi = aqi,
            Pressure = (int)Math.Round(Number(current, "pressure") ?? 0),
            IsDay = Bool(current, "isDay") ?? true,
            SunRise = sunRise,
            SunSet = sunSet,
        };
    }

    private static double? ReadRootAqi(JsonElement root)
    {
        if (!root.TryGetProperty("aqi", out var aqi))
        {
            return null;
        }

        return Number(aqi, "value") ?? Number(aqi, "aqi") ?? (aqi.ValueKind == JsonValueKind.Number ? aqi.GetDouble() : null);
    }

    private static List<DailyWeather> ReadDaily(JsonElement root, DateTimeOffset fetchedAt)
    {
        var result = new List<DailyWeather>();
        if (!root.TryGetProperty("forecastDaily", out var daily) || daily.ValueKind != JsonValueKind.Object)
        {
            return result;
        }

        var temperatures = Values(daily, "temperature");
        var weather = Values(daily, "weather");
        var winds = Values(daily, "wind");
        var aqis = Values(daily, "aqi");
        var sunTimes = Values(daily, "sunRiseSet");
        var dates = Values(daily, "date");

        var count = new[] { temperatures.Count, weather.Count, winds.Count, dates.Count }.Max();
        var today = DateOnly.FromDateTime(fetchedAt.LocalDateTime);
        for (var i = 0; i < count; i++)
        {
            var dayText = WeatherConditionMapper.Describe(ItemScalarText(weather, i) ?? ItemText(weather, i, "from"));
            var nightText = WeatherConditionMapper.Describe(ItemText(weather, i, "to") ?? ItemText(weather, i, "night"));
            var (windDirection, windScale, _) = ReadWind(i < winds.Count ? winds[i] : default);
            if (string.IsNullOrEmpty(windDirection) && i < winds.Count)
            {
                windDirection = ItemText(winds, i, "dirDesc") ?? string.Empty;
            }

            var date = today.AddDays(i);
            var explicitDate = ItemText(dates, i, "value") ?? ItemText(dates, i, "from");
            if (!string.IsNullOrWhiteSpace(explicitDate) && DateOnly.TryParse(explicitDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                date = parsed;
            }

            var sunrise = ItemText(sunTimes, i, "from") ?? string.Empty;
            var sunset = ItemText(sunTimes, i, "to") ?? string.Empty;

            result.Add(new DailyWeather
            {
                Date = date,
                High = ItemNumber(temperatures, i, "from") ?? ItemNumber(temperatures, i, "max") ?? 0,
                Low = ItemNumber(temperatures, i, "to") ?? ItemNumber(temperatures, i, "min") ?? 0,
                DayText = dayText,
                NightText = nightText,
                DayKind = WeatherConditionMapper.Map(dayText),
                NightKind = WeatherConditionMapper.Map(nightText),
                WindDirection = windDirection,
                WindScale = windScale,
                Aqi = (int)Math.Round(ItemNumber(aqis, i, "from") ?? ItemNumber(aqis, i, "value") ?? -1),
                SunRise = sunrise,
                SunSet = sunset,
            });
        }

        return result;
    }

    private static List<HourlyWeather> ReadHourly(JsonElement root, DateTimeOffset fetchedAt)
    {
        var result = new List<HourlyWeather>();
        if (!root.TryGetProperty("forecastHourly", out var hourly) || hourly.ValueKind != JsonValueKind.Object)
        {
            return result;
        }

        var temperatures = Values(hourly, "temperature");
        var weather = Values(hourly, "weather");
        var winds = Values(hourly, "wind");
        var count = new[] { temperatures.Count, weather.Count, winds.Count }.Max();
        for (var i = 0; i < count; i++)
        {
            var time = ItemTime(temperatures, i) ?? ItemTime(weather, i) ?? fetchedAt.AddHours(i);
            var text = WeatherConditionMapper.Describe(ItemScalarText(weather, i));
            var (windDirection, windScale, _) = ReadWind(i < winds.Count ? winds[i] : default);
            if (string.IsNullOrEmpty(windDirection) && i < winds.Count)
            {
                windDirection = ItemText(winds, i, "dirDesc") ?? string.Empty;
            }

            result.Add(new HourlyWeather
            {
                Time = time,
                Temperature = ItemNumber(temperatures, i, "value") ?? ItemNumber(temperatures, i, "from") ?? 0,
                Text = text,
                Kind = WeatherConditionMapper.Map(text),
                WindDirection = windDirection,
                WindScale = windScale,
            });
        }

        return result;
    }

    private static (string Direction, int Scale, double SpeedKmh) ReadWind(JsonElement wind)
    {
        // 小米接口中风力可能直接平铺，也可能包在 { from: {...}, to: {...} } 或 { value: {...} } 里。
        for (var depth = 0; depth < 3 && wind.ValueKind == JsonValueKind.Object; depth++)
        {
            if (wind.TryGetProperty("from", out var from) && from.ValueKind == JsonValueKind.Object)
            {
                wind = from;
            }
            else if (wind.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.Object)
            {
                wind = value;
            }
            else
            {
                break;
            }
        }

        if (wind.ValueKind != JsonValueKind.Object)
        {
            return (string.Empty, 0, 0);
        }

        var direction = Text(wind, "dirDesc") ?? Text(wind, "dir") ?? string.Empty;
        var scale = (int)Math.Round(Number(wind, "scale") ?? 0);
        var speed = Number(wind, "speed") ?? 0; // 小米接口单位为 m/s
        return (direction, scale, Math.Round(speed * 3.6, 1));
    }

    private static (string SunRise, string SunSet) ReadSunTimes(JsonElement root, JsonElement current, int index)
    {
        var rise = Text(current, "sunRise") ?? Text(current, "sunrise");
        var set = Text(current, "sunSet") ?? Text(current, "sunset");
        if (!string.IsNullOrEmpty(rise) && !string.IsNullOrEmpty(set))
        {
            return (rise, set);
        }

        if (root.TryGetProperty("forecastDaily", out var daily))
        {
            var values = Values(daily, "sunRiseSet");
            rise ??= ItemText(values, index, "from");
            set ??= ItemText(values, index, "to");
        }

        return (rise ?? string.Empty, set ?? string.Empty);
    }

    private static List<JsonElement> Values(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var property))
        {
            return new List<JsonElement>();
        }

        if (property.ValueKind == JsonValueKind.Object && property.TryGetProperty("value", out var value))
        {
            property = value;
        }

        return property.ValueKind == JsonValueKind.Array
            ? property.EnumerateArray().ToList()
            : new List<JsonElement>();
    }

    private static JsonElement? Item(List<JsonElement> items, int index) =>
        index >= 0 && index < items.Count ? items[index] : null;

    private static string? ItemText(List<JsonElement> items, int index, string property)
    {
        var item = Item(items, index);
        return item is null ? null : Text(item.Value, property);
    }

    private static double? ItemNumber(List<JsonElement> items, int index, string property)
    {
        var item = Item(items, index);
        return item is null
            ? null
            : item.Value.ValueKind == JsonValueKind.Object
                ? Number(item.Value, property)
                : ScalarNumber(item.Value);
    }

    /// <summary>读取数组元素本身携带的文本：裸字符串、数字，或 { value/from } 对象。</summary>
    private static string? ItemScalarText(List<JsonElement> items, int index)
    {
        var item = Item(items, index);
        if (item is null)
        {
            return null;
        }

        return item.Value.ValueKind switch
        {
            JsonValueKind.String => item.Value.GetString(),
            JsonValueKind.Number => item.Value.GetRawText(),
            JsonValueKind.Object => Text(item.Value, "value") ?? Text(item.Value, "from"),
            _ => null,
        };
    }

    private static double? ScalarNumber(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Number => element.TryGetDouble(out var number) ? number : null,
        JsonValueKind.String => double.TryParse(element.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null,
        JsonValueKind.Object => Number(element, "value") ?? Number(element, "from") ?? Number(element, "max"),
        _ => null,
    };

    private static DateTimeOffset? ItemTime(List<JsonElement> items, int index)
    {
        var item = Item(items, index);
        if (item is null)
        {
            return null;
        }

        var raw = Text(item.Value, "datetime") ?? Text(item.Value, "time");
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }

    /// <summary>读取对象属性，属性本身可能是 { value: ... } 或 { from: ... }。</summary>
    private static string? Text(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value))
        {
            return null;
        }

        switch (value.ValueKind)
        {
            case JsonValueKind.String:
                return value.GetString();
            case JsonValueKind.Number:
                return value.GetRawText();
            case JsonValueKind.Object:
                return Text(value, "value") ?? Text(value, "from") ?? Text(value, "desc") ?? Text(value, "dirDesc");
            default:
                return null;
        }
    }

    private static double? Number(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value))
        {
            return null;
        }

        switch (value.ValueKind)
        {
            case JsonValueKind.Number:
                return value.TryGetDouble(out var number) ? number : null;
            case JsonValueKind.String:
                return double.TryParse(value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : null;
            case JsonValueKind.Object:
                return Number(value, "value") ?? Number(value, "from") ?? Number(value, "max");
            default:
                return null;
        }
    }

    private static bool? Bool(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => bool.TryParse(value.GetString(), out var parsed) ? parsed : null,
            _ => null,
        };
    }
}
