namespace Caluna.Core.Models;

/// <summary>主题模式。</summary>
public enum ThemeMode
{
    System = 0,
    Light = 1,
    Dark = 2,
}

/// <summary>强调色模式：跟随系统或自定义。</summary>
public enum AccentMode
{
    System = 0,
    Custom = 1,
}

/// <summary>外观设置。</summary>
public sealed class AppearanceSettings
{
    /// <summary>深浅色模式；默认浅色，System 表示跟随系统。</summary>
    public ThemeMode Theme { get; set; } = ThemeMode.Light;

    public AccentMode AccentMode { get; set; } = AccentMode.System;

    /// <summary>自定义强调色，形如 “#0067C0”（6 位十六进制 RGB）。</summary>
    public string AccentColor { get; set; } = "#0067C0";

    public AppearanceSettings Clone() => new()
    {
        Theme = Theme,
        AccentMode = AccentMode,
        AccentColor = AccentColor,
    };
}

/// <summary>日历设置。</summary>
public sealed class CalendarSettings
{
    public DayOfWeek FirstDayOfWeek { get; set; } = DayOfWeek.Monday;

    /// <summary>是否在月份格子中显示农历。</summary>
    public bool ShowLunar { get; set; } = true;

    public CalendarSettings Clone() => new()
    {
        FirstDayOfWeek = FirstDayOfWeek,
        ShowLunar = ShowLunar,
    };
}

/// <summary>天气设置。</summary>
public sealed class WeatherSettings
{
    public WeatherLocation Location { get; set; } = WeatherLocation.Beijing;

    public TemperatureUnit Unit { get; set; } = TemperatureUnit.Celsius;

    /// <summary>自动刷新间隔（分钟）；0 表示关闭自动刷新。</summary>
    public int RefreshMinutes { get; set; } = 30;

    public static IReadOnlyList<int> AllowedRefreshMinutes { get; } = new[] { 15, 30, 60, 0 };

    /// <summary>刷新间隔的中文显示文本。</summary>
    public static string RefreshLabel(int minutes) => minutes <= 0 ? "关闭" : $"{minutes} 分钟";

    public WeatherSettings Clone() => new()
    {
        Location = Location,
        Unit = Unit,
        RefreshMinutes = RefreshMinutes,
    };
}

/// <summary>
/// 应用设置根对象，序列化到 %LOCALAPPDATA%\Caluna\settings.json。
/// </summary>
public sealed class AppSettings
{
    public int Version { get; set; } = 1;

    public AppearanceSettings Appearance { get; set; } = new();

    public CalendarSettings Calendar { get; set; } = new();

    public WeatherSettings Weather { get; set; } = new();

    public static AppSettings CreateDefault() => new();

    public AppSettings Clone() => new()
    {
        Version = Version,
        Appearance = Appearance.Clone(),
        Calendar = Calendar.Clone(),
        Weather = Weather.Clone(),
    };

    /// <summary>把非法值收敛到受支持的取值范围内。</summary>
    public AppSettings Normalize()
    {
        Appearance ??= new AppearanceSettings();
        Calendar ??= new CalendarSettings();
        Weather ??= new WeatherSettings();
        Calendar.FirstDayOfWeek = Calendar.FirstDayOfWeek is DayOfWeek.Sunday or DayOfWeek.Monday
            ? Calendar.FirstDayOfWeek
            : DayOfWeek.Monday;
        if (Weather.RefreshMinutes is not (15 or 30 or 60 or 0))
        {
            Weather.RefreshMinutes = 30;
        }

        Weather.Location ??= WeatherLocation.Beijing;
        if (double.IsNaN(Weather.Location.Latitude) || Math.Abs(Weather.Location.Latitude) > 90)
        {
            Weather.Location = WeatherLocation.Beijing;
        }

        if (double.IsNaN(Weather.Location.Longitude) || Math.Abs(Weather.Location.Longitude) > 180)
        {
            Weather.Location = WeatherLocation.Beijing;
        }

        // 强调色统一保存为 #RRGGBB；带 alpha 的输入丢弃 alpha。
        var accent = Appearance.AccentColor?.Trim() ?? string.Empty;
        if (System.Text.RegularExpressions.Regex.IsMatch(accent, "^#[0-9A-Fa-f]{8}$"))
        {
            accent = "#" + accent[3..].ToUpperInvariant();
        }
        else if (System.Text.RegularExpressions.Regex.IsMatch(accent, "^#[0-9A-Fa-f]{6}$"))
        {
            accent = "#" + accent[1..].ToUpperInvariant();
        }
        else
        {
            accent = "#0067C0";
        }

        Appearance.AccentColor = accent;

        if (Appearance.AccentMode == AccentMode.Custom && string.IsNullOrWhiteSpace(Appearance.AccentColor))
        {
            Appearance.AccentMode = AccentMode.System;
        }

        return this;
    }
}

