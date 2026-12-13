namespace Caluna.Core.Models;

/// <summary>当前实况天气。</summary>
public sealed record CurrentWeather
{
    /// <summary>温度，摄氏度。</summary>
    public double Temperature { get; init; }

    /// <summary>体感温度，摄氏度。</summary>
    public double FeelsLike { get; init; }

    /// <summary>相对湿度，百分比。</summary>
    public int Humidity { get; init; }

    /// <summary>天气现象文本，例如“多云”。</summary>
    public string Text { get; init; } = string.Empty;

    public WeatherKind Kind { get; init; } = WeatherKind.Unknown;

    /// <summary>风向描述，例如“西北风”。</summary>
    public string WindDirection { get; init; } = string.Empty;

    /// <summary>风力等级（Beaufort）。</summary>
    public int WindScale { get; init; }

    /// <summary>风速（km/h），小米接口以 m/s 返回，转换后给出可读值。</summary>
    public double WindSpeedKmh { get; init; }

    /// <summary>空气质量指数。</summary>
    public int Aqi { get; init; }

    /// <summary>空气质量等级文本，例如“良”。</summary>
    public string AqiText => Aqi switch
    {
        < 0 => string.Empty,
        <= 50 => "优",
        <= 100 => "良",
        <= 150 => "轻度污染",
        <= 200 => "中度污染",
        <= 300 => "重度污染",
        _ => "严重污染",
    };

    public int Pressure { get; init; }

    public bool IsDay { get; init; }

    /// <summary>日出时间，例如“07:31”。</summary>
    public string SunRise { get; init; } = string.Empty;

    /// <summary>日落时间，例如“16:59”。</summary>
    public string SunSet { get; init; } = string.Empty;
}

/// <summary>逐小时预报。</summary>
public sealed record HourlyWeather
{
    public DateTimeOffset Time { get; init; }

    public double Temperature { get; init; }

    public string Text { get; init; } = string.Empty;

    public WeatherKind Kind { get; init; } = WeatherKind.Unknown;

    public string WindDirection { get; init; } = string.Empty;

    public int WindScale { get; init; }

    /// <summary>小时标签，例如“14:00”。</summary>
    public string TimeLabel => Time.ToLocalTime().ToString("HH:mm");

    /// <summary>仅小时，例如“14”。</summary>
    public string HourLabel => Time.ToLocalTime().ToString("HH");
}

/// <summary>每日预报。</summary>
public sealed record DailyWeather
{
    public DateOnly Date { get; init; }

    public double High { get; init; }

    public double Low { get; init; }

    /// <summary>白天天气文本。</summary>
    public string DayText { get; init; } = string.Empty;

    /// <summary>夜间天气文本。</summary>
    public string NightText { get; init; } = string.Empty;

    public WeatherKind DayKind { get; init; } = WeatherKind.Unknown;

    public WeatherKind NightKind { get; init; } = WeatherKind.Unknown;

    public string WindDirection { get; init; } = string.Empty;

    public int WindScale { get; init; }

    public int Aqi { get; init; }

    public string SunRise { get; init; } = string.Empty;

    public string SunSet { get; init; } = string.Empty;

    /// <summary>列表中的日期文本，例如“12月13日”。</summary>
    public string DateLabel => $"{Date.Month}月{Date.Day}日";

    /// <summary>星期文本，例如“周六”。</summary>
    public string WeekdayLabel => WeekdayText(Date.DayOfWeek);

    /// <summary>是否今天。</summary>
    public bool IsToday => Date == DateOnly.FromDateTime(DateTime.Now);

    internal static string WeekdayText(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "周一",
        DayOfWeek.Tuesday => "周二",
        DayOfWeek.Wednesday => "周三",
        DayOfWeek.Thursday => "周四",
        DayOfWeek.Friday => "周五",
        DayOfWeek.Saturday => "周六",
        _ => "周日",
    };
}

/// <summary>一次天气查询的完整结果。</summary>
public sealed record WeatherSnapshot
{
    /// <summary>空结果，用于初始状态。</summary>
    public static WeatherSnapshot Empty { get; } = new();

    public WeatherLocation Location { get; init; } = WeatherLocation.Beijing;

    public CurrentWeather? Current { get; init; }

    public IReadOnlyList<HourlyWeather> Hourly { get; init; } = Array.Empty<HourlyWeather>();

    public IReadOnlyList<DailyWeather> Daily { get; init; } = Array.Empty<DailyWeather>();

    /// <summary>数据获取时间（本地时区）。</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>数据是否来自本地缓存。</summary>
    public bool IsFromCache { get; init; }

    /// <summary>错误信息，成功时为 null。</summary>
    public string? Error { get; init; }

    /// <summary>是否成功获取到了实况数据。</summary>
    public bool HasData => Current is not null;

    /// <summary>更新时间的可读文本，例如“14:32 更新”。</summary>
    public string UpdatedText => UpdatedAt == default
        ? "尚未更新"
        : $"{UpdatedAt.ToLocalTime():HH:mm} 更新";

    /// <summary>今天剩余小时起的小时级预报（用于日视图），最多 24 条。</summary>
    public IReadOnlyList<HourlyWeather> TodayHourly => Hourly
        .Where(h => h.Time.ToLocalTime().Date == DateTime.Today)
        .OrderBy(h => h.Time)
        .ToList();

    /// <summary>按指定日期筛选逐小时预报。</summary>
    public IReadOnlyList<HourlyWeather> GetHourly(DateOnly date) => Hourly
        .Where(h => DateOnly.FromDateTime(h.Time.ToLocalTime().DateTime) == date)
        .OrderBy(h => h.Time)
        .ToList();
}
