using System.Collections.ObjectModel;
using System.Globalization;
using Caluna.Core.Calendar;
using Caluna.Core.Models;
using Caluna.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Caluna.Desktop.ViewModels;

/// <summary>日历视图模式。</summary>
public enum CalendarViewMode
{
    Month,
    Year,
    Day,
}

/// <summary>月视图中的一个日期格子。</summary>
public sealed partial class DayCell : ObservableObject
{
    [ObservableProperty]
    private DateOnly date;

    [ObservableProperty]
    private string dayNumberText = string.Empty;

    [ObservableProperty]
    private string lunarText = string.Empty;

    [ObservableProperty]
    private string badgeText = string.Empty;

    [ObservableProperty]
    private bool hasBadge;

    [ObservableProperty]
    private bool isWorkdayBadge;

    [ObservableProperty]
    private bool isSelected;

    [ObservableProperty]
    private bool isToday;

    [ObservableProperty]
    private bool isCurrentMonth = true;

    [ObservableProperty]
    private bool isRestDay;

    [ObservableProperty]
    private bool isWeekend;

    [ObservableProperty]
    private string tooltip = string.Empty;

    /// <summary>是否显示“今天”的环形描边。</summary>
    public bool ShowTodayRing => IsToday && !IsSelected;

    partial void OnIsTodayChanged(bool value) => OnPropertyChanged(nameof(ShowTodayRing));

    partial void OnIsSelectedChanged(bool value) => OnPropertyChanged(nameof(ShowTodayRing));
}

/// <summary>年视图中的迷你日期格子。</summary>
public sealed partial class MiniDayCell : ObservableObject
{
    [ObservableProperty]
    private string dayNumberText = string.Empty;

    [ObservableProperty]
    private bool isToday;

    [ObservableProperty]
    private bool isSelected;

    [ObservableProperty]
    private bool isCurrentMonth;

    [ObservableProperty]
    private bool isRestDay;

    [ObservableProperty]
    private DateOnly date;
}

/// <summary>年视图中的一个月。</summary>
public sealed partial class MiniMonth : ObservableObject
{
    [ObservableProperty]
    private int year;

    [ObservableProperty]
    private int month;

    public string Title => $"{Month}月";

    public ObservableCollection<MiniDayCell> Days { get; } = new();

    [ObservableProperty]
    private bool containsToday;

    [ObservableProperty]
    private bool isActive;

    partial void OnMonthChanged(int value) => OnPropertyChanged(nameof(Title));
}

/// <summary>日历页：年 / 月 / 日三种视图。</summary>
public sealed partial class CalendarViewModel : ObservableObject, IDisposable
{
    private readonly ICalendarService _calendar;
    private readonly ILunarCalendarService _lunar;
    private readonly ISettingsService _settings;
    private readonly WeatherViewModel _weather;

    private readonly List<DayCell> _monthCells = new(42);
    private readonly List<MiniMonth> _miniMonths = new(12);

    private int _year;
    private int _month;
    private DayOfWeek _firstDayOfWeek = DayOfWeek.Monday;
    private bool _showLunar = true;

    public CalendarViewModel(
        ICalendarService calendar,
        ILunarCalendarService lunar,
        ISettingsService settings,
        WeatherViewModel weather)
    {
        _calendar = calendar;
        _lunar = lunar;
        _settings = settings;
        _weather = weather;

        var today = DateOnly.FromDateTime(DateTime.Now);
        _year = today.Year;
        _month = today.Month;
        SelectedDate = today;

        for (var i = 0; i < 42; i++)
        {
            var cell = new DayCell();
            _monthCells.Add(cell);
            Days.Add(cell);
        }

        for (var month = 1; month <= 12; month++)
        {
            var mini = new MiniMonth { Year = _year, Month = month };
            for (var i = 0; i < 42; i++)
            {
                mini.Days.Add(new MiniDayCell());
            }

            _miniMonths.Add(mini);
            MiniMonths.Add(mini);
        }

        PreviousCommand = new RelayCommand(() => StepPage(-1), () => CanGoPrevious);
        NextCommand = new RelayCommand(() => StepPage(1), () => CanGoNext);
        TodayCommand = new RelayCommand(GoToToday);
        ShowMonthCommand = new RelayCommand(() => ViewMode = CalendarViewMode.Month);
        ShowYearCommand = new RelayCommand(() => ViewMode = CalendarViewMode.Year);
        ShowDayCommand = new RelayCommand(() => ViewMode = CalendarViewMode.Day);
        HeaderClickCommand = new RelayCommand(
            () =>
            {
                if (ViewMode == CalendarViewMode.Day)
                {
                    ViewMode = CalendarViewMode.Month;
                }
                else if (ViewMode == CalendarViewMode.Month)
                {
                    ViewMode = CalendarViewMode.Year;
                }
            },
            () => CanClickHeader);
        SelectDayCommand = new RelayCommand<DayCell>(cell =>
        {
            if (cell is not null)
            {
                Select(cell, openDayView: false);
            }
        });
        OpenDayCommand = new RelayCommand<DayCell>(cell =>
        {
            if (cell is not null)
            {
                Select(cell, openDayView: true);
            }
        });
        SelectMiniMonthCommand = new RelayCommand<MiniMonth>(mini =>
        {
            if (mini is null)
            {
                return;
            }

            _year = mini.Year;
            _month = mini.Month;
            ViewMode = CalendarViewMode.Month;
            RefreshMonth();
        });

        _settings.Changed += OnSettingsChanged;
        _weather.SnapshotChanged += OnWeatherUpdated;

        ApplyDisplaySettings();
        RefreshAll();
    }

    public ObservableCollection<DayCell> Days { get; } = new();

    public ObservableCollection<MiniMonth> MiniMonths { get; } = new();

    public ObservableCollection<HourRow> HourlyRows { get; } = new();

    public ObservableCollection<string> WeekdayHeaders { get; } = new();

    public IRelayCommand PreviousCommand { get; }

    public IRelayCommand NextCommand { get; }

    public IRelayCommand TodayCommand { get; }

    public IRelayCommand ShowMonthCommand { get; }

    public IRelayCommand ShowYearCommand { get; }

    public IRelayCommand ShowDayCommand { get; }

    public IRelayCommand<DayCell> SelectDayCommand { get; }

    public IRelayCommand<DayCell> OpenDayCommand { get; }

    public IRelayCommand<MiniMonth> SelectMiniMonthCommand { get; }

    public IRelayCommand HeaderClickCommand { get; }

    public event EventHandler? DayDetailChanged;

    [ObservableProperty]
    private CalendarViewMode viewMode = CalendarViewMode.Month;

    [ObservableProperty]
    private string headerTitle = string.Empty;

    [ObservableProperty]
    private string headerSubtitle = string.Empty;

    [ObservableProperty]
    private string headerTooltip = string.Empty;

    [ObservableProperty]
    private bool canClickHeader;

    [ObservableProperty]
    private string arrowUpTooltip = "上个月";

    [ObservableProperty]
    private string arrowDownTooltip = "下个月";

    [ObservableProperty]
    private string dayTitlePrefix = string.Empty;

    [ObservableProperty]
    private string dayTitleDay = string.Empty;

    [ObservableProperty]
    private DateOnly selectedDate;

    [ObservableProperty]
    private string selectedDateTitle = string.Empty;

    [ObservableProperty]
    private string selectedWeekdayText = string.Empty;

    [ObservableProperty]
    private string selectedLunarText = string.Empty;

    [ObservableProperty]
    private string selectedHolidayText = string.Empty;

    [ObservableProperty]
    private bool hasHoliday;

    [ObservableProperty]
    private bool isSelectedRestDay;

    [ObservableProperty]
    private bool isSelectedToday;

    [ObservableProperty]
    private bool hasDayWeather;

    [ObservableProperty]
    private string dayWeatherText = string.Empty;

    [ObservableProperty]
    private string dayWeatherHighText = string.Empty;

    [ObservableProperty]
    private string dayWeatherLowText = string.Empty;

    [ObservableProperty]
    private string dayWeatherRangeText = string.Empty;

    [ObservableProperty]
    private string dayWeatherWindText = string.Empty;

    [ObservableProperty]
    private string daySunriseText = string.Empty;

    [ObservableProperty]
    private string daySunsetText = string.Empty;

    [ObservableProperty]
    private string dayWeatherNote = string.Empty;

    [ObservableProperty]
    private WeatherKind dayWeatherKind = WeatherKind.Unknown;

    [ObservableProperty]
    private bool showHourlyInfoBar;

    public bool IsMonthView => ViewMode == CalendarViewMode.Month;

    public bool IsYearView => ViewMode == CalendarViewMode.Year;

    public bool IsDayView => ViewMode == CalendarViewMode.Day;

    /// <summary>年视图与月视图显示周期切换箭头，日视图隐藏。</summary>
    public bool ShowPeriodArrows => ViewMode != CalendarViewMode.Day;

    public bool CanGoPrevious => !(_year == 1900 && _month == 1) && _year >= 1900;

    public bool CanGoNext => !(_year == 2100 && _month == 12) && _year <= 2100;

    /// <summary>滚轮翻页：返回 false 表示不处理（例如日视图里让列表滚动）。</summary>
    public bool StepPage(int direction)
    {
        switch (ViewMode)
        {
            case CalendarViewMode.Month:
                NavigateMonth(direction);
                break;
            case CalendarViewMode.Year:
                var year = Math.Clamp(_year + direction, 1900, 2100);
                if (year != _year)
                {
                    _year = year;
                    RefreshAll();
                }
                else
                {
                    return false;
                }

                break;
            case CalendarViewMode.Day:
                // 日视图的滚轮用于滚动逐小时列表，不切换日期。
                return false;
        }

        return true;
    }

    private void NavigateMonth(int direction)
    {
        var next = new DateOnly(_year, _month, 1).AddMonths(direction);
        if (next.Year is < 1900 or > 2100)
        {
            return;
        }

        _year = next.Year;
        _month = next.Month;
        RefreshAll();
    }

    private void GoToToday()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        _year = today.Year;
        _month = today.Month;
        SelectDate(today);
        RefreshAll();
    }

    private void Select(DayCell cell, bool openDayView)
    {
        _year = cell.Date.Year;
        _month = cell.Date.Month;
        SelectDate(cell.Date);
        if (openDayView)
        {
            ViewMode = CalendarViewMode.Day;
        }

        RefreshMonth();
        UpdateDayDetail();
    }

    private void SelectDate(DateOnly date)
    {
        SelectedDate = date;
        foreach (var cell in _monthCells)
        {
            cell.IsSelected = cell.Date == date;
        }

        foreach (var mini in _miniMonths)
        {
            foreach (var cell in mini.Days)
            {
                cell.IsSelected = cell.Date == date;
            }
        }

        UpdateHeader();
        UpdateDayDetail();
    }

    private void RefreshAll()
    {
        RefreshMonth();
        RefreshYear();
        UpdateDayDetail();
        UpdateHeader();
    }

    private void RefreshMonth()
    {
        var month = _calendar.GetMonth(_year, _month, _firstDayOfWeek);
        for (var i = 0; i < _monthCells.Count; i++)
        {
            var cell = _monthCells[i];
            var day = month.Days[i];
            cell.Date = day.Date;
            cell.DayNumberText = day.DayNumber.ToString();
            cell.IsCurrentMonth = day.IsCurrentMonth;
            cell.IsToday = day.IsToday;
            cell.IsWeekend = day.IsWeekend;
            cell.IsRestDay = day.IsRestDay;
            cell.IsSelected = day.Date == SelectedDate;
            cell.LunarText = day.Holiday is not null
                ? day.Holiday.Name
                : _showLunar ? day.Lunar.ShortText : string.Empty;
            cell.BadgeText = day.Badge;
            cell.HasBadge = !string.IsNullOrEmpty(day.Badge);
            cell.IsWorkdayBadge = day.Holiday?.Kind == HolidayKind.Workday;
            cell.Tooltip = BuildTooltip(day);
        }

        WeekdayHeaders.Clear();
        foreach (var header in month.WeekdayHeaders)
        {
            WeekdayHeaders.Add(header);
        }

        UpdateHeader();

        foreach (var mini in _miniMonths)
        {
            mini.IsActive = mini.Year == _year && mini.Month == _month;
        }
    }

    private void RefreshYear()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        foreach (var mini in _miniMonths)
        {
            var data = _calendar.GetMonth(_year, mini.Month, _firstDayOfWeek);
            mini.Year = _year;
            for (var i = 0; i < mini.Days.Count; i++)
            {
                var cell = mini.Days[i];
                var day = data.Days[i];
                cell.Date = day.Date;
                cell.DayNumberText = day.DayNumber.ToString();
                cell.IsToday = day.IsToday;
                cell.IsCurrentMonth = day.IsCurrentMonth;
                cell.IsRestDay = day.IsRestDay;
                cell.IsSelected = day.Date == SelectedDate;
            }

            mini.ContainsToday = _year == today.Year && mini.Month == today.Month;
        }
    }

    private static string BuildTooltip(CalendarDay day)
    {
        var parts = new List<string> { day.Date.ToString("yyyy-MM-dd") };
        if (day.Holiday is not null)
        {
            parts.Add(day.Holiday.Description);
        }

        parts.Add($"农历{day.Lunar.Text}");
        parts.Add(day.IsRestDay ? "休息日" : "工作日");
        return string.Join(" · ", parts);
    }

    private void UpdateHeader()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var lunar = _lunar.GetLunarDate(new DateOnly(_year, _month, 15));

        switch (ViewMode)
        {
            case CalendarViewMode.Year:
                HeaderTitle = $"{_year}年";
                HeaderSubtitle = $"农历{lunar.GanZhi}{lunar.Zodiac}年 · 共 12 个月";
                break;
            case CalendarViewMode.Day:
                HeaderTitle = $"{SelectedDate.Month}月{SelectedDate.Day}日";
                HeaderSubtitle = $"{WeekdayName(SelectedDate.DayOfWeek)} · {_lunar.GetLunarDate(SelectedDate).GanZhi}{_lunar.GetLunarDate(SelectedDate).Zodiac}年";
                break;
            default:
                HeaderTitle = $"{_year}年{_month}月";
                HeaderSubtitle = _year == today.Year && _month == today.Month
                    ? $"本月 · 农历{lunar.GanZhi}{lunar.Zodiac}年"
                    : $"农历{lunar.GanZhi}{lunar.Zodiac}年";
                break;
        }

        HeaderTooltip = ViewMode switch
        {
            CalendarViewMode.Day => SelectedDate.ToString("yyyy年M月d日", CultureInfo.InvariantCulture),
            CalendarViewMode.Month => $"查看 {_year} 年",
            _ => string.Empty,
        };
        CanClickHeader = ViewMode != CalendarViewMode.Year;
        ArrowUpTooltip = ViewMode == CalendarViewMode.Year ? "上一年" : "上个月";
        ArrowDownTooltip = ViewMode == CalendarViewMode.Year ? "下一年" : "下个月";
        DayTitlePrefix = $"{SelectedDate.Month}月";
        DayTitleDay = SelectedDate.Day.ToString(CultureInfo.InvariantCulture);
        OnPropertyChanged(nameof(ShowPeriodArrows));
        HeaderClickCommand.NotifyCanExecuteChanged();

        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        PreviousCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
    }

    private void UpdateDayDetail()
    {
        if (SelectedDate < _calendar.MinDate)
        {
            SelectedDate = _calendar.MinDate;
        }
        else if (SelectedDate > _calendar.MaxDate)
        {
            SelectedDate = _calendar.MaxDate;
        }

        var day = _calendar.GetDay(SelectedDate);
        SelectedDateTitle = $"{day.Year}年{day.Month}月{day.DayNumber}日";
        SelectedWeekdayText = WeekdayName(day.DayOfWeek);
        SelectedLunarText = $"农历{day.Lunar.MonthName}{day.Lunar.DayName} · {day.Lunar.GanZhi}{day.Lunar.Zodiac}年";
        HasHoliday = day.Holiday is not null;
        IsSelectedRestDay = day.IsRestDay;
        IsSelectedToday = day.Date == DateOnly.FromDateTime(DateTime.Now);

        if (day.Holiday is not null)
        {
            SelectedHolidayText = day.Holiday.Kind == HolidayKind.Workday
                ? $"调休上班 · {day.Holiday.Name}"
                : day.Holiday.IsInLieu ? $"{day.Holiday.Name} · 调休放假" : $"法定节假日 · {day.Holiday.Name}";
        }
        else
        {
            SelectedHolidayText = day.IsRestDay ? "周末休息日" : "普通工作日";
        }

        UpdateDayWeather();
        DayDetailChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateDayWeather()
    {
        var info = _weather.GetDayInfo(SelectedDate);
        HourlyRows.Clear();
        ShowHourlyInfoBar = false;

        if (info is null)
        {
            HasDayWeather = false;
            DayWeatherNote = "暂无该日期的天气数据。天气服务仅提供未来 15 天预报，今天的逐小时详情最完整。";
            DayWeatherText = "—";
            DayWeatherHighText = "--";
            DayWeatherLowText = "--";
            DayWeatherRangeText = string.Empty;
            DayWeatherWindText = string.Empty;
            DaySunriseText = "—";
            DaySunsetText = "—";
            DayWeatherKind = WeatherKind.Unknown;
            return;
        }

        HasDayWeather = true;
        DayWeatherText = info.Text;
        DayWeatherHighText = info.HighText;
        DayWeatherLowText = info.LowText;
        DayWeatherRangeText = $"{info.LowText} ~ {info.HighText}";
        DayWeatherWindText = info.WindText;
        DaySunriseText = string.IsNullOrWhiteSpace(info.SunriseText) ? "—" : info.SunriseText;
        DaySunsetText = string.IsNullOrWhiteSpace(info.SunsetText) ? "—" : info.SunsetText;
        DayWeatherKind = info.Kind;

        HourlyRows.Clear();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var isToday = SelectedDate == today;
        var rows = _weather.GetHourlyRows(SelectedDate);
        DayWeatherNote = isToday
            ? "今天剩余时段的逐小时预报"
            : info.HasHourly
                ? "该日期的逐小时预报（接口覆盖今天与明天）"
                : "该日期没有逐小时预报";

        var byHour = new Dictionary<int, HourRow>();
        foreach (var row in rows)
        {
            if (row.TimeLabel.Length >= 2 &&
                int.TryParse(row.TimeLabel[..2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var hour))
            {
                byHour[hour] = row;
            }
        }

        for (var hour = 0; hour < 24; hour++)
        {
            if (byHour.TryGetValue(hour, out var row))
            {
                HourlyRows.Add(row);
                continue;
            }

            HourlyRows.Add(new HourRow
            {
                TimeLabel = $"{hour:00}:00",
                TemperatureText = "—",
                Text = string.Empty,
                Kind = WeatherKind.Unknown,
                WindText = string.Empty,
                HasData = false,
                IsCurrent = isToday && hour == DateTime.Now.Hour,
            });
        }

        ShowHourlyInfoBar = rows.Count == 0;
    }

    /// <summary>按天移动选中日期（键盘方向键）。</summary>
    public void MoveSelection(int days)
    {
        var date = SelectedDate.AddDays(days);
        if (date < _calendar.MinDate || date > _calendar.MaxDate)
        {
            return;
        }

        _year = date.Year;
        _month = date.Month;
        SelectDate(date);
        RefreshMonth();
    }

    /// <summary>返回上一级视图：日 → 月 → 年。</summary>
    public void GoBack()
    {
        if (ViewMode == CalendarViewMode.Day)
        {
            ViewMode = CalendarViewMode.Month;
        }
        else if (ViewMode == CalendarViewMode.Month)
        {
            ViewMode = CalendarViewMode.Year;
        }
    }

    /// <summary>直接切换视图模式（键盘快捷键）。</summary>
    public void SetView(CalendarViewMode mode) => ViewMode = mode;

    private static string WeekdayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "星期一",
        DayOfWeek.Tuesday => "星期二",
        DayOfWeek.Wednesday => "星期三",
        DayOfWeek.Thursday => "星期四",
        DayOfWeek.Friday => "星期五",
        DayOfWeek.Saturday => "星期六",
        _ => "星期日",
    };

    private void ApplyDisplaySettings()
    {
        var calendar = _settings.Settings.Calendar;
        _firstDayOfWeek = calendar.FirstDayOfWeek;
        _showLunar = calendar.ShowLunar;
    }

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        if (e.CalendarChanged)
        {
            ApplyDisplaySettings();
            RefreshAll();
        }

        if (e.WeatherChanged)
        {
            UpdateDayWeather();
        }
    }

    private void OnWeatherUpdated(object? sender, EventArgs e)
    {
        UpdateDayWeather();
    }

    partial void OnViewModeChanged(CalendarViewMode value)
    {
        OnPropertyChanged(nameof(IsMonthView));
        OnPropertyChanged(nameof(IsYearView));
        OnPropertyChanged(nameof(IsDayView));
        UpdateHeader();
        if (value == CalendarViewMode.Day)
        {
            UpdateDayDetail();
        }

        if (value == CalendarViewMode.Month)
        {
            RefreshMonth();
        }
        else if (value == CalendarViewMode.Year)
        {
            RefreshYear();
        }
    }

    partial void OnSelectedDateChanged(DateOnly value)
    {
        UpdateDayDetail();
    }

    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
        _weather.SnapshotChanged -= OnWeatherUpdated;
    }
}
