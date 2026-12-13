using Caluna.Core.Models;

namespace Caluna.Core.Calendar;

/// <summary>
/// 农历转换服务。
/// </summary>
public interface ILunarCalendarService
{
    /// <summary>把公历日期转换为农历信息。</summary>
    LunarDateInfo GetLunarDate(DateOnly date);

    /// <summary>农历数据支持的公历日期范围。</summary>
    (DateOnly Min, DateOnly Max) SupportedRange { get; }
}

/// <inheritdoc />
public sealed class LunarCalendarService : ILunarCalendarService
{
    private static readonly DateOnly MinSupported = new(1900, 1, 31);
    private static readonly DateOnly MaxSupported = new(2100, 12, 31);

    public (DateOnly Min, DateOnly Max) SupportedRange => (MinSupported, MaxSupported);

    public LunarDateInfo GetLunarDate(DateOnly date)
    {
        var clamped = date < MinSupported ? MinSupported : date > MaxSupported ? MaxSupported : date;
        var result = LunarData.ToLunar(clamped);
        return new LunarDateInfo
        {
            LunarYear = result.Year,
            LunarMonth = result.Month,
            LunarDay = result.Day,
            IsLeapMonth = result.IsLeap,
            MonthName = result.MonthName,
            DayName = result.DayName,
            GanZhi = result.GanZhi,
            Zodiac = result.Zodiac,
        };
    }
}
