namespace Caluna.Core.Models;

/// <summary>
/// 农历日期信息（含干支、生肖与中文字面量）。
/// </summary>
public sealed record LunarDateInfo
{
    /// <summary>农历年（干支纪年所对应的公历年份，例如 2026 表示 丙午年）。</summary>
    public int LunarYear { get; init; }

    /// <summary>农历月，1 表示正月，12 表示腊月。</summary>
    public int LunarMonth { get; init; }

    /// <summary>农历日，1 表示初一。</summary>
    public int LunarDay { get; init; }

    /// <summary>是否为闰月。</summary>
    public bool IsLeapMonth { get; init; }

    /// <summary>月份名称，例如“正月”“闰六月”。</summary>
    public string MonthName { get; init; } = string.Empty;

    /// <summary>日期名称，例如“初一”“廿三”。</summary>
    public string DayName { get; init; } = string.Empty;

    /// <summary>干支纪年，例如“丙午”。</summary>
    public string GanZhi { get; init; } = string.Empty;

    /// <summary>生肖，例如“马”。</summary>
    public string Zodiac { get; init; } = string.Empty;

    /// <summary>完整中文表述，例如“闰六月初一”。</summary>
    public string Text => MonthName + DayName;

    /// <summary>月份（初一至初十显示为“初十”，其余仍显示月份）之外的紧凑文本，用于月视图格子。</summary>
    public string ShortText => LunarDay == 1 ? MonthName : DayName;
}
