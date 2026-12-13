using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Threading;
using Caluna.Core.Abstractions;
using Caluna.Core.Models;
using Caluna.Core.Settings;
using Caluna.Core.Weather;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Caluna.Desktop.ViewModels;

/// <summary>小时级预报的一列。</summary>
public sealed record HourItem
{
    public required string TimeLabel { get; init; }

    public required string TemperatureText { get; init; }

    public required WeatherKind Kind { get; init; }

    public required string Text { get; init; }

    public string WindText { get; init; } = string.Empty;

    public bool IsNow { get; init; }
}

/// <summary>逐小时列表中的一行（日视图）。</summary>
public sealed record HourRow
{
    public required string TimeLabel { get; init; }

    public required string TemperatureText { get; init; }

    public required string Text { get; init; }

    public required WeatherKind Kind { get; init; }

    public string WindText { get; init; } = string.Empty;

    public bool IsCurrent { get; init; }

    public bool HasData { get; init; } = true;
}

/// <summary>某一天的天气摘要。</summary>
public sealed record DayWeatherInfo
{
    public required DateOnly Date { get; init; }

    public required string HighText { get; init; }

    public required string LowText { get; init; }

    public required string Text { get; init; }

    public required WeatherKind Kind { get; init; }

    public required string SunriseText { get; init; }

    public required string SunsetText { get; init; }

    public string WindText { get; init; } = string.Empty;

    public string AqiText { get; init; } = string.Empty;

    /// <summary>该日期是否有逐小时数据（仅今天通常有）。</summary>
    public bool HasHourly { get; init; }
}

/// <summary>天气页与设置页共享的天气状态。</summary>
public sealed partial class WeatherViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settings;
    private readonly IWeatherService _weather;
    private readonly IWeatherCache _cache;
    private readonly ILocationService _location;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _refreshTimer = new();

    private WeatherSnapshot _snapshot = WeatherSnapshot.Empty;
    private CancellationTokenSource? _loadingCts;
    private bool _disposed;

    public WeatherViewModel(
        ISettingsService settings,
        IWeatherService weather,
        IWeatherCache cache,
        ILocationService location)
    {
        _settings = settings;
        _weather = weather;
        _cache = cache;
        _location = location;

        _refreshTimer.Tick += OnRefreshTimerTick;
        _settings.Changed += OnSettingsChanged;
        RestartTimer();

        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync(force: true));
        UseCurrentLocationCommand = new AsyncRelayCommand(UseCurrentLocationAsync);
    }

    public IAsyncRelayCommand RefreshCommand { get; }

    public IAsyncRelayCommand UseCurrentLocationCommand { get; }

    /// <summary>定位/城市切换的结果消息，供界面即时提示。</summary>
    public event EventHandler<WeatherMessage>? MessageRaised;

    /// <summary>天气数据被替换后触发（缓存或网络），供日历页刷新当日天气。</summary>
    public event EventHandler? SnapshotChanged;

    public WeatherSnapshot Snapshot => _snapshot;

    public WeatherLocation Location => _settings.Settings.Weather.Location;

    public TemperatureUnit Unit => _settings.Settings.Weather.Unit;

    public ObservableCollection<HourItem> HourlyItems { get; } = new();

    public ObservableCollection<DayItem> DailyItems { get; } = new();

    [ObservableProperty]
    private string cityName = string.Empty;

    [ObservableProperty]
    private string cityDetail = string.Empty;

    [ObservableProperty]
    private string updatedText = "尚未更新";

    [ObservableProperty]
    private string temperatureText = "--";

    [ObservableProperty]
    private string feelsLikeText = string.Empty;

    [ObservableProperty]
    private string conditionText = string.Empty;

    [ObservableProperty]
    private string humidityText = string.Empty;

    [ObservableProperty]
    private string windText = string.Empty;

    [ObservableProperty]
    private string aqiText = string.Empty;

    [ObservableProperty]
    private string pressureText = string.Empty;

    [ObservableProperty]
    private string sunriseText = string.Empty;

    [ObservableProperty]
    private string sunsetText = string.Empty;

    [ObservableProperty]
    private string todayHighLowText = string.Empty;

    [ObservableProperty]
    private string todayRangeText = string.Empty;

    [ObservableProperty]
    private double todayProgress;

    [ObservableProperty]
    private WeatherKind kind = WeatherKind.Unknown;

    [ObservableProperty]
    private bool isDay = true;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool hasData;

    [ObservableProperty]
    private bool isFromCache;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private bool hasError;

    public string UnitText => TemperatureFormatter.Symbol(Unit);

    /// <summary>启动时先读缓存再联网刷新。</summary>
    public async Task InitializeAsync()
    {
        var cached = await _cache.ReadAsync(Location);
        if (cached is not null && cached.HasData)
        {
            ApplySnapshot(cached, fromCache: true);
        }

        await RefreshAsync();
    }

    public async Task RefreshAsync(bool force = false)
    {
        if (_loadingCts is not null && !force)
        {
            return;
        }

        _loadingCts?.Cancel();
        _loadingCts?.Dispose();
        _loadingCts = new CancellationTokenSource();
        var token = _loadingCts.Token;

        IsLoading = true;
        ErrorMessage = null;
        HasError = false;

        try
        {
            var snapshot = await _weather.GetWeatherAsync(Location, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            if (snapshot.HasData)
            {
                ApplySnapshot(snapshot, fromCache: false);
                await _cache.WriteAsync(snapshot, token);
                MessageRaised?.Invoke(this, new WeatherMessage(WeatherMessageKind.Info, $"{snapshot.Location.Name}天气已更新"));
            }
            else
            {
                ErrorMessage = snapshot.Error ?? "天气数据获取失败，请稍后重试。";
                HasError = true;
                if (!HasData)
                {
                    ApplySnapshot(snapshot, fromCache: false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 主动取消：保留既有数据。
        }
        catch (Exception ex)
        {
            ErrorMessage = $"天气更新失败：{ex.Message}";
            HasError = true;
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                IsLoading = false;
            }
        }
    }

    public async Task UseCurrentLocationAsync()
    {
        try
        {
            var position = await _location.GetCurrentLocationAsync();
            var location = await _weather.ReverseGeocodeAsync(position)
                           ?? new WeatherLocation
                           {
                               Name = "当前位置",
                               Province = string.Empty,
                               Latitude = position.Latitude,
                               Longitude = position.Longitude,
                               Source = "当前位置",
                           };

            location = location with { Source = "当前位置" };
            await SaveLocationAsync(location);
            MessageRaised?.Invoke(this, new WeatherMessage(WeatherMessageKind.Success, $"已切换到 {location.DisplayName}"));
        }
        catch (InvalidOperationException ex)
        {
            MessageRaised?.Invoke(this, new WeatherMessage(WeatherMessageKind.Error, ex.Message));
        }
        catch (Exception ex)
        {
            MessageRaised?.Invoke(this, new WeatherMessage(WeatherMessageKind.Error, $"定位失败：{ex.Message}"));
        }
    }

    /// <summary>保存位置并立即刷新天气。</summary>
    public async Task SaveLocationAsync(WeatherLocation location)
    {
        await _settings.UpdateAsync(s => s.Weather.Location = location);
        ApplyLocationTexts();
        await RefreshAsync(force: true);
    }

    /// <summary>按选中日期取天气摘要；没有预报时返回今天或 null。</summary>
    public DayWeatherInfo? GetDayInfo(DateOnly date)
    {
        if (!HasData)
        {
            return null;
        }

        var daily = _snapshot.Daily.FirstOrDefault(d => d.Date == date);
        var hourly = _snapshot.GetHourly(date);
        if (daily is null && hourly.Count == 0)
        {
            return null;
        }

        var unit = Unit;
        var current = _snapshot.Current;
        var high = daily?.High ?? hourly.MaxBy(h => h.Temperature)?.Temperature ?? current?.Temperature ?? 0;
        var low = daily?.Low ?? hourly.MinBy(h => h.Temperature)?.Temperature ?? current?.Temperature ?? 0;

        return new DayWeatherInfo
        {
            Date = date,
            HighText = TemperatureFormatter.WithDegree(high, unit),
            LowText = TemperatureFormatter.WithDegree(low, unit),
            Text = daily?.DayText is { Length: > 0 } text ? text : (hourly.FirstOrDefault()?.Text ?? current?.Text ?? "—"),
            Kind = daily?.DayKind ?? hourly.FirstOrDefault()?.Kind ?? current?.Kind ?? WeatherKind.Unknown,
            SunriseText = FormatClock(daily?.SunRise ?? current?.SunRise),
            SunsetText = FormatClock(daily?.SunSet ?? current?.SunSet),
            WindText = daily is null ? string.Empty : $"{daily.WindDirection} {TemperatureFormatter.Wind(daily.WindScale)}",
            AqiText = daily is null ? string.Empty : $"AQI {daily.Aqi}",
            HasHourly = hourly.Count > 0,
        };
    }

    /// <summary>构造某一天的逐小时列表，只保留接口真正返回了数据的小时。</summary>
    public IReadOnlyList<HourRow> GetHourlyRows(DateOnly date)
    {
        var unit = Unit;
        var currentHour = DateTime.Now.Hour;
        var today = DateOnly.FromDateTime(DateTime.Now);

        return _snapshot.GetHourly(date)
            .OrderBy(h => h.Time)
            .Select(weather => new HourRow
            {
                TimeLabel = weather.Time.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture),
                TemperatureText = TemperatureFormatter.WithDegree(weather.Temperature, unit),
                Text = DescribeText(weather.Text, weather.Kind),
                Kind = weather.Kind,
                WindText = $"{weather.WindDirection} {TemperatureFormatter.Wind(weather.WindScale)}",
                IsCurrent = date == today && weather.Time.ToLocalTime().Hour == currentHour,
            })
            .ToList();
    }

    /// <summary>把接口返回的 ISO 时间格式化为“HH:mm”。</summary>
    private static string FormatClock(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
            ? value.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture)
            : raw;
    }

    private async void OnRefreshTimerTick(object? sender, EventArgs e)
    {
        if (!HasData)
        {
            return;
        }

        await RefreshAsync(force: true);
    }

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        if (e.WeatherChanged)
        {
            ApplySnapshot(_snapshot, IsFromCache);
            ApplyLocationTexts();
            RestartTimer();

            if (e.Previous.Weather.Location != e.Current.Weather.Location)
            {
                _ = RefreshAsync(force: true);
            }
        }

        if (e.AppearanceChanged || e.CalendarChanged)
        {
            ApplySnapshot(_snapshot, IsFromCache);
        }
    }

    private void RestartTimer()
    {
        _refreshTimer.Stop();
        var minutes = _settings.Settings.Weather.RefreshMinutes;
        if (minutes > 0)
        {
            _refreshTimer.Interval = TimeSpan.FromMinutes(minutes);
            _refreshTimer.Start();
        }
    }

    private void ApplyLocationTexts()
    {
        CityName = Location.Name;
        CityDetail = Location.DisplayName == Location.Name ? Location.Province : Location.DisplayName;
        if (string.IsNullOrWhiteSpace(CityDetail))
        {
            CityDetail = Location.Source;
        }
    }

    private void ApplySnapshot(WeatherSnapshot snapshot, bool fromCache)
    {
        if (!_dispatcher.CheckAccess())
        {
            _dispatcher.Invoke(() => ApplySnapshot(snapshot, fromCache));
            return;
        }

        _snapshot = snapshot;
        HasData = snapshot.HasData;
        IsFromCache = fromCache && snapshot.HasData;
        UpdatedText = snapshot.HasData ? snapshot.UpdatedText : "尚未更新";
        ApplyLocationTexts();

        var unit = Unit;
        var current = snapshot.Current;
        Kind = current?.Kind ?? WeatherKind.Unknown;
        IsDay = current?.IsDay ?? true;

        if (current is not null)
        {
            TemperatureText = TemperatureFormatter.WithDegree(current.Temperature, unit);
            FeelsLikeText = $"{TemperatureFormatter.WithDegree(current.FeelsLike, unit)} 体感";
            ConditionText = current.Text;
            HumidityText = $"{current.Humidity}%";
            WindText = $"{current.WindDirection} {TemperatureFormatter.Wind(current.WindScale)}";
            AqiText = current.Aqi >= 0 ? $"{current.Aqi} {current.AqiText}" : "—";
            PressureText = current.Pressure > 0 ? $"{current.Pressure} hPa" : "—";
            SunriseText = FormatClock(current.SunRise) is { Length: > 0 } rise ? rise : "—";
            SunsetText = FormatClock(current.SunSet) is { Length: > 0 } set ? set : "—";
        }
        else
        {
            TemperatureText = "--";
            FeelsLikeText = string.Empty;
            ConditionText = snapshot.Error ?? "暂无天气数据";
            HumidityText = "—";
            WindText = "—";
            AqiText = "—";
            PressureText = "—";
            SunriseText = "—";
            SunsetText = "—";
        }

        var today = DateOnly.FromDateTime(DateTime.Now);
        var todayInfo = snapshot.Daily.FirstOrDefault(d => d.Date == today);
        var todayHourly = snapshot.TodayHourly;
        if (todayInfo is not null)
        {
            TodayHighLowText = $"{TemperatureFormatter.WithDegree(todayInfo.High, unit)} / {TemperatureFormatter.WithDegree(todayInfo.Low, unit)}";
            TodayRangeText = $"{todayInfo.DayText}  {TemperatureFormatter.WithDegree(todayInfo.High, unit)} ~ {TemperatureFormatter.WithDegree(todayInfo.Low, unit)}";
        }
        else if (todayHourly.Count > 0)
        {
            var high = todayHourly.Max(h => h.Temperature);
            var low = todayHourly.Min(h => h.Temperature);
            TodayHighLowText = $"{TemperatureFormatter.WithDegree(high, unit)} / {TemperatureFormatter.WithDegree(low, unit)}";
            TodayRangeText = $"今日 {todayHourly[0].Text}  {TemperatureFormatter.WithDegree(high, unit)} ~ {TemperatureFormatter.WithDegree(low, unit)}";
        }
        else
        {
            TodayHighLowText = "-- / --";
            TodayRangeText = "暂无今日预报";
        }

        UpdateRangeBar(snapshot);
        SnapshotChanged?.Invoke(this, EventArgs.Empty);

        HourlyItems.Clear();
        foreach (var hour in snapshot.Hourly.Take(48))
        {
            var isNow = snapshot.Current is not null &&
                        Math.Abs((hour.Time.ToLocalTime() - DateTimeOffset.Now).TotalMinutes) < 30;
            HourlyItems.Add(new HourItem
            {
                TimeLabel = hour.TimeLabel,
                TemperatureText = TemperatureFormatter.WithDegree(hour.Temperature, unit),
                Kind = hour.Kind,
                Text = DescribeText(hour.Text, hour.Kind),
                WindText = TemperatureFormatter.Wind(hour.WindScale),
                IsNow = isNow,
            });
        }

        DailyItems.Clear();
        foreach (var day in snapshot.Daily.Take(15))
        {
            DailyItems.Add(new DayItem
            {
                DateLabel = day.IsToday ? "今天" : day.DateLabel,
                WeekdayLabel = day.WeekdayLabel,
                HighText = TemperatureFormatter.WithDegree(day.High, unit),
                LowText = TemperatureFormatter.WithDegree(day.Low, unit),
                Text = day.DayText,
                NightText = day.NightText,
                Kind = day.DayKind,
                NightKind = day.NightKind,
                IsToday = day.IsToday,
                AqiText = day.Aqi >= 0 ? $"AQI {day.Aqi}" : string.Empty,
                WindText = $"{day.WindDirection} {TemperatureFormatter.Wind(day.WindScale)}",
            });
        }

        OnPropertyChanged(nameof(UnitText));
    }

    /// <summary>接口偶尔用数字编码表示天气，此时回退为分类文案；无法识别时留空。</summary>
    private static string DescribeText(string? text, WeatherKind kind)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            return text.Trim();
        }

        return kind == WeatherKind.Unknown ? string.Empty : WeatherConditionMapper.Describe(kind);
    }

    private void UpdateRangeBar(WeatherSnapshot snapshot)
    {
        var daily = snapshot.Daily;
        var current = snapshot.Current;
        if (daily.Count == 0 || current is null)
        {
            TodayProgress = 0;
            return;
        }

        var today = daily.FirstOrDefault(d => d.Date == DateOnly.FromDateTime(DateTime.Now)) ?? daily[0];
        var low = today.Low;
        var high = today.High;
        TodayProgress = high <= low ? 50 : Math.Clamp((current.Temperature - low) / (high - low) * 100, 0, 100);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _refreshTimer.Stop();
        _loadingCts?.Cancel();
        _loadingCts?.Dispose();
        _settings.Changed -= OnSettingsChanged;
    }
}

/// <summary>星期预报列表中的一行。</summary>
public sealed record DayItem
{
    public required string DateLabel { get; init; }

    public required string WeekdayLabel { get; init; }

    public required string HighText { get; init; }

    public required string LowText { get; init; }

    public required string Text { get; init; }

    public string NightText { get; init; } = string.Empty;

    public required WeatherKind Kind { get; init; }

    public WeatherKind NightKind { get; init; }

    public bool IsToday { get; init; }

    public string AqiText { get; init; } = string.Empty;

    public string WindText { get; init; } = string.Empty;
}

public enum WeatherMessageKind
{
    Info,
    Success,
    Error,
}

/// <summary>界面提示消息。</summary>
public sealed record WeatherMessage(WeatherMessageKind Kind, string Text);
