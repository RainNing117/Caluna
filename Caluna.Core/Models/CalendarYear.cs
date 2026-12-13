namespace Caluna.Core.Models;

/// <summary>
/// 一整年的数据：12 个月，用于年视图。
/// </summary>
public sealed record CalendarYear
{
    public int Year { get; init; }

    /// <summary>年标题，例如“2026年”。</summary>
    public string Title => $"{Year}年";

    public DayOfWeek FirstDayOfWeek { get; init; } = DayOfWeek.Monday;

    /// <summary>1 月到 12 月，共 12 项。</summary>
    public IReadOnlyList<CalendarMonth> Months { get; init; } = Array.Empty<CalendarMonth>();

    public CalendarMonth? GetMonth(int month) =>
        Months.FirstOrDefault(m => m.Month == month);
}
