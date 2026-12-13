using Caluna.Core.Models;

namespace Caluna.Core.Calendar;

/// <summary>
/// 日历数据服务：把农历、节假日与公历组合为可直接绑定的月 / 年数据结构。
/// </summary>
public interface ICalendarService
{
    /// <summary>构造某月的日历数据（42 格，按指定周起始日排列）。</summary>
    CalendarMonth GetMonth(int year, int month, DayOfWeek firstDayOfWeek = DayOfWeek.Monday);

    /// <summary>构造某年的 12 个月数据，用于年视图。</summary>
    CalendarYear GetYear(int year, DayOfWeek firstDayOfWeek = DayOfWeek.Monday);

    /// <summary>构造单日数据。</summary>
    CalendarDay GetDay(DateOnly date);

    /// <summary>获取星期表头。</summary>
    IReadOnlyList<string> GetWeekdayHeaders(DayOfWeek firstDayOfWeek = DayOfWeek.Monday);

    /// <summary>该日期是否在数据支持范围内。</summary>
    bool IsSupportedDate(DateOnly date);

    /// <summary>数据支持的最早日期。</summary>
    DateOnly MinDate { get; }

    /// <summary>数据支持的最晚日期。</summary>
    DateOnly MaxDate { get; }
}

/// <inheritdoc />
public sealed class CalendarService : ICalendarService
{
    private static readonly string[] ShortWeekdays = { "日", "一", "二", "三", "四", "五", "六" };

    private readonly ILunarCalendarService _lunar;
    private readonly IHolidayService _holidays;

    public CalendarService(ILunarCalendarService lunar, IHolidayService holidays)
    {
        _lunar = lunar;
        _holidays = holidays;
    }

    public DateOnly MinDate { get; } = new(1900, 1, 31);

    public DateOnly MaxDate { get; } = new(2100, 12, 31);

    public bool IsSupportedDate(DateOnly date) => date >= MinDate && date <= MaxDate;

    public IReadOnlyList<string> GetWeekdayHeaders(DayOfWeek firstDayOfWeek = DayOfWeek.Monday)
    {
        var headers = new string[7];
        for (var i = 0; i < 7; i++)
        {
            headers[i] = ShortWeekdays[((int)firstDayOfWeek + i) % 7];
        }

        return headers;
    }

    public CalendarMonth GetMonth(int year, int month, DayOfWeek firstDayOfWeek = DayOfWeek.Monday)
    {
        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(month), month, "月份必须在 1-12 之间。");
        }

        var first = new DateOnly(year, month, 1);
        var offset = ((int)first.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
        var start = first.AddDays(-offset);

        var days = new List<CalendarDay>(42);
        for (var i = 0; i < 42; i++)
        {
            var date = start.AddDays(i);
            days.Add(CreateDay(date, date.Month == month && date.Year == year));
        }

        return new CalendarMonth
        {
            Year = year,
            Month = month,
            MonthName = $"{month}月",
            Days = days,
            WeekdayHeaders = GetWeekdayHeaders(firstDayOfWeek),
            FirstDayOfWeek = firstDayOfWeek,
        };
    }

    public CalendarYear GetYear(int year, DayOfWeek firstDayOfWeek = DayOfWeek.Monday)
    {
        var months = new List<CalendarMonth>(12);
        for (var month = 1; month <= 12; month++)
        {
            months.Add(GetMonth(year, month, firstDayOfWeek));
        }

        return new CalendarYear
        {
            Year = year,
            Months = months,
            FirstDayOfWeek = firstDayOfWeek,
        };
    }

    public CalendarDay GetDay(DateOnly date) => CreateDay(date, true);

    private CalendarDay CreateDay(DateOnly date, bool isCurrentMonth)
    {
        var holiday = _holidays.GetHoliday(date);
        var isWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        var isRestDay = holiday is not null
            ? holiday.Kind == HolidayKind.Holiday
            : isWeekend;

        return new CalendarDay
        {
            Date = date,
            IsCurrentMonth = isCurrentMonth,
            IsToday = date == DateOnly.FromDateTime(DateTime.Now),
            IsWeekend = isWeekend,
            Lunar = _lunar.GetLunarDate(date),
            Holiday = holiday,
            IsRestDay = isRestDay,
        };
    }
}
