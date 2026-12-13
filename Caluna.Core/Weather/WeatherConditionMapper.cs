namespace Caluna.Core.Weather;

using Caluna.Core.Models;

/// <summary>
/// 把小米天气接口返回的天气代码或中文天气现象映射为分类与显示文本。
/// 接口的 <c>weather</c> 字段是数字代码（如 "0" 表示晴），这里按官方代码表翻译成中文。
/// </summary>
public static class WeatherConditionMapper
{
    private static readonly Dictionary<int, (WeatherKind Kind, string Text)> Codes = new()
    {
        [0] = (WeatherKind.Sunny, "晴"),
        [1] = (WeatherKind.PartlyCloudy, "多云"),
        [2] = (WeatherKind.Overcast, "阴"),
        [3] = (WeatherKind.Rain, "阵雨"),
        [4] = (WeatherKind.Thunderstorm, "雷阵雨"),
        [5] = (WeatherKind.Thunderstorm, "雷阵雨伴有冰雹"),
        [6] = (WeatherKind.Sleet, "雨夹雪"),
        [7] = (WeatherKind.LightRain, "小雨"),
        [8] = (WeatherKind.Rain, "中雨"),
        [9] = (WeatherKind.HeavyRain, "大雨"),
        [10] = (WeatherKind.HeavyRain, "暴雨"),
        [11] = (WeatherKind.HeavyRain, "大暴雨"),
        [12] = (WeatherKind.HeavyRain, "特大暴雨"),
        [13] = (WeatherKind.Snow, "阵雪"),
        [14] = (WeatherKind.Snow, "小雪"),
        [15] = (WeatherKind.Snow, "中雪"),
        [16] = (WeatherKind.Snow, "大雪"),
        [17] = (WeatherKind.Snow, "暴雪"),
        [18] = (WeatherKind.Fog, "雾"),
        [19] = (WeatherKind.Sleet, "冻雨"),
        [20] = (WeatherKind.Windy, "沙尘暴"),
        [21] = (WeatherKind.LightRain, "小到中雨"),
        [22] = (WeatherKind.Rain, "中到大雨"),
        [23] = (WeatherKind.HeavyRain, "大到暴雨"),
        [24] = (WeatherKind.HeavyRain, "暴雨到大暴雨"),
        [25] = (WeatherKind.HeavyRain, "大暴雨到特大暴雨"),
        [26] = (WeatherKind.Snow, "小到中雪"),
        [27] = (WeatherKind.Snow, "中到大雪"),
        [28] = (WeatherKind.Snow, "大到暴雪"),
        [29] = (WeatherKind.Windy, "浮尘"),
        [30] = (WeatherKind.Windy, "扬沙"),
        [31] = (WeatherKind.Windy, "强沙尘暴"),
        [32] = (WeatherKind.Fog, "浓雾"),
        [33] = (WeatherKind.Fog, "强浓雾"),
        [34] = (WeatherKind.Haze, "中度霾"),
        [35] = (WeatherKind.Haze, "重度霾"),
        [36] = (WeatherKind.Haze, "严重霾"),
        [37] = (WeatherKind.Fog, "大雾"),
        [38] = (WeatherKind.Fog, "特强浓雾"),
    };

    /// <summary>把接口的天气代码或中文文本映射为天气分类。</summary>
    public static WeatherKind Map(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return WeatherKind.Unknown;
        }

        var value = text.Trim();
        if (int.TryParse(value, out var code) && Codes.TryGetValue(code, out var mapped))
        {
            return mapped.Kind;
        }

        if (value.Contains("雷", StringComparison.Ordinal))
        {
            return WeatherKind.Thunderstorm;
        }

        if (value.Contains("暴雨", StringComparison.Ordinal) || value.Contains("大雨", StringComparison.Ordinal) ||
            value.Contains("强降雨", StringComparison.Ordinal))
        {
            return WeatherKind.HeavyRain;
        }

        if (value.Contains("雨夹雪", StringComparison.Ordinal) || value.Contains("冻雨", StringComparison.Ordinal))
        {
            return WeatherKind.Sleet;
        }

        if (value.Contains("雪", StringComparison.Ordinal))
        {
            return WeatherKind.Snow;
        }

        if (value.Contains("雨", StringComparison.Ordinal))
        {
            return value.Contains('小') || value.Contains("阵雨", StringComparison.Ordinal)
                ? WeatherKind.LightRain
                : WeatherKind.Rain;
        }

        if (value.Contains("雾", StringComparison.Ordinal) || value.Contains("霾", StringComparison.Ordinal))
        {
            return value.Contains("霾", StringComparison.Ordinal) ? WeatherKind.Haze : WeatherKind.Fog;
        }

        if (value.Contains("沙", StringComparison.Ordinal) || value.Contains("尘", StringComparison.Ordinal) ||
            value.Contains("风", StringComparison.Ordinal))
        {
            return WeatherKind.Windy;
        }

        if (value.Contains("阴", StringComparison.Ordinal))
        {
            return WeatherKind.Overcast;
        }

        if (value.Contains("多云", StringComparison.Ordinal))
        {
            return WeatherKind.PartlyCloudy;
        }

        if (value.Contains('晴', StringComparison.Ordinal))
        {
            return WeatherKind.Sunny;
        }

        return WeatherKind.Unknown;
    }

    /// <summary>把接口返回的原始文本/代码转换为界面直接显示的中文天气文字。</summary>
    public static string Describe(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var value = raw.Trim();
        if (int.TryParse(value, out var code))
        {
            return Codes.TryGetValue(code, out var mapped) ? mapped.Text : value;
        }

        return value;
    }

    /// <summary>天气分类对应的显示文本（用于无原始文本时的兜底）。</summary>
    public static string Describe(WeatherKind kind) => kind switch
    {
        WeatherKind.Sunny => "晴",
        WeatherKind.PartlyCloudy => "多云",
        WeatherKind.Cloudy => "多云",
        WeatherKind.Overcast => "阴",
        WeatherKind.LightRain => "小雨",
        WeatherKind.Rain => "中雨",
        WeatherKind.HeavyRain => "大雨",
        WeatherKind.Thunderstorm => "雷阵雨",
        WeatherKind.Snow => "雪",
        WeatherKind.Sleet => "雨夹雪",
        WeatherKind.Fog => "雾",
        WeatherKind.Haze => "霾",
        WeatherKind.Windy => "大风",
        _ => string.Empty,
    };
}
