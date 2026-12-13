namespace Caluna.Core.Models;

/// <summary>日期类型：普通日、法定节假日（休）、调休上班日（班）。</summary>
public enum HolidayKind
{
    /// <summary>普通日期。</summary>
    None = 0,

    /// <summary>法定节假日 / 调休放假（日历中标记“休”）。</summary>
    Holiday = 1,

    /// <summary>调休上班日，即周末需要补班的日期（日历中标记“班”）。</summary>
    Workday = 2,
}

/// <summary>
/// 节假日信息，来源于 chinese-days 数据集。
/// </summary>
public sealed record HolidayInfo
{
    public DateOnly Date { get; init; }

    public HolidayKind Kind { get; init; }

    /// <summary>节日中文名称，例如“春节”。</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>节日英文名称，例如“Spring Festival”。</summary>
    public string NameEn { get; init; } = string.Empty;

    /// <summary>是否属于调休放假（并非法定节假日当天，但同样放假）。</summary>
    public bool IsInLieu { get; init; }

    /// <summary>日历格子右上角显示的角标：“休”或“班”。</summary>
    public string Badge => Kind switch
    {
        HolidayKind.Holiday => "休",
        HolidayKind.Workday => "班",
        _ => string.Empty,
    };

    /// <summary>是否休息日（法定节假日或调休放假）。</summary>
    public bool IsRestDay => Kind == HolidayKind.Holiday;

    /// <summary>用于提示文本的完整描述，例如“春节（调休）”。</summary>
    public string Description => IsInLieu && Kind == HolidayKind.Holiday ? Name + "（调休）" : Name;
}
