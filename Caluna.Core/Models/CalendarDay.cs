namespace Caluna.Core.Models;

/// <summary>
/// 日历中的一天，包含公历、农历与节假日标注。
/// </summary>
public sealed record CalendarDay
{
    public DateOnly Date { get; init; }

    /// <summary>该日是否属于当前展示的月份（月视图补齐的前后月份日期为 false）。</summary>
    public bool IsCurrentMonth { get; init; }

    /// <summary>是否为系统当前日期。</summary>
    public bool IsToday { get; init; }

    /// <summary>是否为周末（周六、周日）。</summary>
    public bool IsWeekend { get; init; }

    /// <summary>公历日，1-31。</summary>
    public int DayNumber => Date.Day;

    public int Month => Date.Month;

    public int Year => Date.Year;

    public DayOfWeek DayOfWeek => Date.DayOfWeek;

    public LunarDateInfo Lunar { get; init; } = new();

    /// <summary>节假日 / 调休信息，普通日期为 null。</summary>
    public HolidayInfo? Holiday { get; init; }

    /// <summary>是否休息日：法定节假日，或者没有补班的周末。</summary>
    public bool IsRestDay { get; init; }

    /// <summary>格子中的角标文本（“休”“班”）。</summary>
    public string Badge => Holiday?.Badge ?? string.Empty;

    /// <summary>格子中显示的状态文本，例如“春节”“调休上班”。</summary>
    public string StatusText => Holiday switch
    {
        null => string.Empty,
        { Kind: HolidayKind.Workday } => "班",
        { IsInLieu: true } => "调休",
        _ => Holiday.Name,
    };
}
