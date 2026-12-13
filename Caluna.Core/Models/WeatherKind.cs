namespace Caluna.Core.Models;

/// <summary>天气状况分类，用于选择图标与配色。</summary>
public enum WeatherKind
{
    Unknown = 0,
    Sunny,
    PartlyCloudy,
    Cloudy,
    Overcast,
    LightRain,
    Rain,
    HeavyRain,
    Thunderstorm,
    Snow,
    Sleet,
    Fog,
    Haze,
    Windy,
}

/// <summary>温度单位。</summary>
public enum TemperatureUnit
{
    Celsius = 0,
    Fahrenheit = 1,
}

/// <summary>温度的显示转换。</summary>
public static class TemperatureFormatter
{
    public static double Convert(double celsius, TemperatureUnit unit) =>
        unit == TemperatureUnit.Fahrenheit ? celsius * 9d / 5d + 32d : celsius;

    /// <summary>不保留小数的显示，例如 “21°”。</summary>
    public static string WithDegree(double celsius, TemperatureUnit unit) =>
        $"{Math.Round(Convert(celsius, unit), 0, MidpointRounding.AwayFromZero):0}°";

    /// <summary>不使用度符号的数值文本。</summary>
    public static string Value(double celsius, TemperatureUnit unit) =>
        $"{Math.Round(Convert(celsius, unit), 0, MidpointRounding.AwayFromZero):0}";

    public static string Symbol(TemperatureUnit unit) => unit == TemperatureUnit.Fahrenheit ? "°F" : "°C";

    public static string Wind(int scale) => scale <= 0 ? "微风" : $"{scale}级";
}
