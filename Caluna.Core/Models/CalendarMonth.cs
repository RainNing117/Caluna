namespace Caluna.Core.Models;

/// <summary>
/// 一个月的数据：包含补齐为整周的日期格子（通常 42 格）与星期表头。
/// </summary>
public sealed record CalendarMonth
{
    public int Year { get; init; }

    public int Month { get; init; }

    /// <summary>六月/九月等中文月份名。</summary>
    public string MonthName { get; init; } = string.Empty;

    /// <summary>月份标题，例如“2026年12月”。</summary>
    public string Title => $"{Year}年{Month}月";

    /// <summary>简短标题，例如“12月”。</summary>
    public string ShortTitle => $"{Month}月";

    /// <summary>该月第一天。</summary>
    public DateOnly FirstDate => new(Year, Month, 1);

    /// <summary>该月最后一天。</summary>
    public DateOnly LastDate => FirstDate.AddMonths(1).AddDays(-1);

    /// <summary>该月天数。</summary>
    public int DayCount => DateTime.DaysInMonth(Year, Month);

    /// <summary>按周组织的日期格子，长度固定为 42（6 行 × 7 列）。</summary>
    public IReadOnlyList<CalendarDay> Days { get; init; } = Array.Empty<CalendarDay>();

    /// <summary>星期表头，长度为 7，顺序由周起始日决定。</summary>
    public IReadOnlyList<string> WeekdayHeaders { get; init; } = Array.Empty<string>();

    /// <summary>周起始日。</summary>
    public DayOfWeek FirstDayOfWeek { get; init; } = DayOfWeek.Monday;

    /// <summary>该月实际占用的行数（4-6）。</summary>
    public int WeekCount => Days.Count == 0 ? 0 : (int)Math.Ceiling(Days.Count / 7d);

    /// <summary>该月内所有属于本月的日期（按自然顺序）。</summary>
    public IReadOnlyList<CalendarDay> DaysOfMonth => Days.Where(d => d.IsCurrentMonth).ToList();
}
