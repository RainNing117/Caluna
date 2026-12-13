using System.Globalization;
using System.Reflection;
using System.Windows.Media;
using System.Windows.Threading;
using Caluna.Core.Abstractions;
using Caluna.Core.Models;
using Caluna.Core.Settings;
using Caluna.Core.Weather;
using Caluna.Desktop.Services;
using Caluna.Desktop.Theming;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using iNKORE.UI.WPF.Modern;
using iNKORE.UI.WPF.Modern.Controls;

namespace Caluna.Desktop.ViewModels;

/// <summary>设置页视图模型：外观、日历、天气与关于。</summary>
public sealed partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settings;
    private readonly IThemeService _theme;
    private readonly IWeatherService _weather;
    private readonly DialogService _dialogs;
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(4) };

    public SettingsViewModel(
        ISettingsService settings,
        IThemeService theme,
        IWeatherService weather,
        DialogService dialogs,
        WeatherViewModel weatherViewModel)
    {
        _settings = settings;
        _theme = theme;
        _weather = weather;
        _dialogs = dialogs;

        Weather = weatherViewModel;

        SetThemeCommand = new RelayCommand<string>(value => SetTheme(value));
        SetAccentModeCommand = new RelayCommand<string>(value => SetAccentMode(value));
        SetFirstDayCommand = new RelayCommand<string>(value => SetFirstDayOfWeek(value));
        SetUnitCommand = new RelayCommand<string>(value => SetUnit(value));
        SetRefreshCommand = new RelayCommand<string>(value => SetRefresh(value));

        ApplyAccentCommand = new AsyncRelayCommand(ApplyAccentAsync);
        PickAccentColorCommand = new AsyncRelayCommand(PickAccentColorAsync);
        SearchCityCommand = new AsyncRelayCommand(SearchCityAsync);
        ApplyCoordinatesCommand = new AsyncRelayCommand(ApplyCoordinatesAsync);
        ResetCommand = new AsyncRelayCommand(ResetAsync);
        RefreshWeatherCommand = new AsyncRelayCommand(() => Weather.RefreshAsync(force: true));

        _statusTimer.Tick += (_, _) =>
        {
            _statusTimer.Stop();
            HasStatus = false;
        };

        _settings.Changed += OnSettingsChanged;
        if (_theme is ThemeService themeService)
        {
            themeService.PaletteUpdated += OnPaletteUpdated;
        }

        LoadFromSettings();
        VersionText = $"Caluna {GetVersion()}";
        UpdateAccentPreview();
    }

    public WeatherViewModel Weather { get; }

    public IRelayCommand<string> SetThemeCommand { get; }

    public IRelayCommand<string> SetAccentModeCommand { get; }

    public IRelayCommand<string> SetFirstDayCommand { get; }

    public IRelayCommand<string> SetUnitCommand { get; }

    public IRelayCommand<string> SetRefreshCommand { get; }

    public IAsyncRelayCommand ApplyAccentCommand { get; }

    public IAsyncRelayCommand PickAccentColorCommand { get; }

    public IAsyncRelayCommand SearchCityCommand { get; }

    public IAsyncRelayCommand ApplyCoordinatesCommand { get; }

    public IAsyncRelayCommand ResetCommand { get; }

    public IAsyncRelayCommand RefreshWeatherCommand { get; }

    /// <summary>主题下拉框索引：0 跟随系统、1 浅色、2 深色。</summary>
    public int ThemeIndex
    {
        get => IsThemeLight ? 1 : IsThemeDark ? 2 : 0;
        set
        {
            if (value == ThemeIndex)
            {
                return;
            }

            SetTheme(value switch { 1 => "Light", 2 => "Dark", _ => "System" });
        }
    }

    /// <summary>强调色来源下拉框索引：0 跟随系统、1 自定义。</summary>
    public int AccentModeIndex
    {
        get => IsAccentCustom ? 1 : 0;
        set
        {
            if (value == AccentModeIndex)
            {
                return;
            }

            SetAccentMode(value == 1 ? "Custom" : "System");
        }
    }

    /// <summary>每周第一天下拉框索引：0 周一、1 周日。</summary>
    public int FirstDayIndex
    {
        get => IsSundayFirst ? 1 : 0;
        set
        {
            if (value == FirstDayIndex)
            {
                return;
            }

            SetFirstDayOfWeek(value == 1 ? "Sunday" : "Monday");
        }
    }

    /// <summary>温度单位下拉框索引：0 摄氏、1 华氏。</summary>
    public int UnitIndex
    {
        get => IsFahrenheit ? 1 : 0;
        set
        {
            if (value == UnitIndex)
            {
                return;
            }

            SetUnit(value == 1 ? "Fahrenheit" : "Celsius");
        }
    }

    /// <summary>刷新频率下拉框索引：15 分钟、30 分钟、60 分钟、不自动刷新。</summary>
    public int RefreshIndex
    {
        get => IsRefresh15 ? 0 : IsRefresh30 ? 1 : IsRefresh60 ? 2 : 3;
        set
        {
            if (value == RefreshIndex)
            {
                return;
            }

            SetRefresh(value switch { 0 => "15", 1 => "30", 2 => "60", _ => "0" });
        }
    }

    public string VersionText { get; }

    /// <summary>主题色来源的展示文本。</summary>
    public string AccentSummaryText => IsAccentCustom ? AccentHex : "跟随系统";

    public string DataSourceText => "天气数据：小米天气 · 节假日：chinese-days（2004–2027）· 农历：内置 1900–2100 年数据";

    [ObservableProperty]
    private bool isThemeSystem;

    [ObservableProperty]
    private bool isThemeLight = true;

    [ObservableProperty]
    private bool isThemeDark;

    [ObservableProperty]
    private bool isAccentSystem = true;

    [ObservableProperty]
    private bool isAccentCustom;

    [ObservableProperty]
    private string accentHex = "#0067C0";

    [ObservableProperty]
    private string accentError = string.Empty;

    [ObservableProperty]
    private bool hasAccentError;

    [ObservableProperty]
    private Brush accentPreviewBrush = Brushes.Transparent;

    [ObservableProperty]
    private bool isMondayFirst = true;

    [ObservableProperty]
    private bool isSundayFirst;

    [ObservableProperty]
    private bool showLunar = true;

    [ObservableProperty]
    private bool isCelsius = true;

    [ObservableProperty]
    private bool isFahrenheit;

    [ObservableProperty]
    private bool isRefresh15;

    [ObservableProperty]
    private bool isRefresh30 = true;

    [ObservableProperty]
    private bool isRefresh60;

    [ObservableProperty]
    private bool isRefreshOff;

    [ObservableProperty]
    private string latitudeText = string.Empty;

    [ObservableProperty]
    private string longitudeText = string.Empty;

    [ObservableProperty]
    private string coordinateError = string.Empty;

    [ObservableProperty]
    private bool hasCoordinateError;

    [ObservableProperty]
    private bool isLocating;

    [ObservableProperty]
    private bool isSearchingCity;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatus;

    [ObservableProperty]
    private bool isStatusError;

    /// <summary>状态条严重级别：普通提示或错误。</summary>
    public InfoBarSeverity StatusSeverity => IsStatusError ? InfoBarSeverity.Error : InfoBarSeverity.Informational;

    partial void OnIsStatusErrorChanged(bool value) => OnPropertyChanged(nameof(StatusSeverity));

    public void SetTheme(string? value)
    {
        var mode = value switch
        {
            "Light" => ThemeMode.Light,
            "Dark" => ThemeMode.Dark,
            _ => ThemeMode.System,
        };

        // 立即切换（不等待异步落盘）：即使磁盘写入失败，界面主题也能马上响应。
        var current = _settings.Settings.Appearance;
        _theme.Apply(new Caluna.Core.Models.AppearanceSettings
        {
            Theme = mode,
            AccentMode = current.AccentMode,
            AccentColor = current.AccentColor,
        });

        SyncThemeFlags(mode);
        _ = _settings.UpdateAsync(s => s.Appearance.Theme = mode);
    }

    public void SetAccentMode(string? value)
    {
        var mode = value == "Custom" ? AccentMode.Custom : AccentMode.System;
        _ = _settings.UpdateAsync(s => s.Appearance.AccentMode = mode);
        SyncAccentFlags(mode);
        UpdateAccentPreview();
    }

    public void SetFirstDayOfWeek(string? value)
    {
        var first = value == "Sunday" ? DayOfWeek.Sunday : DayOfWeek.Monday;
        _ = _settings.UpdateAsync(s => s.Calendar.FirstDayOfWeek = first);
        IsMondayFirst = first == DayOfWeek.Monday;
        IsSundayFirst = first == DayOfWeek.Sunday;
        OnPropertyChanged(nameof(FirstDayIndex));
    }

    public void SetUnit(string? value)
    {
        var unit = value == "Fahrenheit" ? TemperatureUnit.Fahrenheit : TemperatureUnit.Celsius;
        _ = _settings.UpdateAsync(s => s.Weather.Unit = unit);
        IsCelsius = unit == TemperatureUnit.Celsius;
        IsFahrenheit = unit == TemperatureUnit.Fahrenheit;
        OnPropertyChanged(nameof(UnitIndex));
    }

    public void SetRefresh(string? value)
    {
        var minutes = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 30;
        if (!WeatherSettings.AllowedRefreshMinutes.Contains(minutes))
        {
            minutes = 30;
        }

        _ = _settings.UpdateAsync(s => s.Weather.RefreshMinutes = minutes);
        SyncRefreshFlags(minutes);
    }

    partial void OnShowLunarChanged(bool value)
    {
        _ = _settings.UpdateAsync(s => s.Calendar.ShowLunar = value);
    }

    private async Task ApplyAccentAsync()
    {
        var text = AccentHex.Trim();
        if (!ThemeService.TryParseColor(text, out var color))
        {
            HasAccentError = true;
            AccentError = "请输入形如 #0067C0 的十六进制颜色。";
            return;
        }

        HasAccentError = false;
        AccentError = string.Empty;
        var hex = ThemeService.ToHex(color);
        await _settings.UpdateAsync(s =>
        {
            s.Appearance.AccentMode = AccentMode.Custom;
            s.Appearance.AccentColor = hex;
        });
        AccentHex = hex;
        SyncAccentFlags(AccentMode.Custom);
        UpdateAccentPreview();
        ShowStatus($"强调色已更新为 {hex}", isError: false);
    }

    private async Task PickAccentColorAsync()
    {
        var picked = await _dialogs.PickAccentColorAsync(AccentHex);
        if (picked is null)
        {
            return;
        }

        AccentHex = picked;
        await ApplyAccentAsync();
    }

    private async Task SearchCityAsync()
    {
        IsSearchingCity = true;
        try
        {
            var candidate = await _dialogs.PickCityAsync();
            if (candidate is null)
            {
                return;
            }

            await Weather.SaveLocationAsync(candidate.ToLocation("手动选择"));
            SyncCoordinatesFromWeather();
            ShowStatus($"已切换到 {candidate.DisplayName}", isError: false);
        }
        finally
        {
            IsSearchingCity = false;
        }
    }

    private async Task ApplyCoordinatesAsync()
    {
        if (!double.TryParse(LatitudeText, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude) ||
            !double.TryParse(LongitudeText, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude))
        {
            HasCoordinateError = true;
            CoordinateError = "请输入有效的数字坐标，例如 39.9042 与 116.4074。";
            return;
        }

        if (Math.Abs(latitude) > 90 || Math.Abs(longitude) > 180)
        {
            HasCoordinateError = true;
            CoordinateError = "纬度需在 -90~90 之间，经度需在 -180~180 之间。";
            return;
        }

        HasCoordinateError = false;
        CoordinateError = string.Empty;

        var position = new GeoPosition { Latitude = latitude, Longitude = longitude };
        var location = await _weather.ReverseGeocodeAsync(position);
        location ??= new WeatherLocation
        {
            Name = "自定义位置",
            Province = string.Empty,
        };

        location = location with
        {
            Latitude = latitude,
            Longitude = longitude,
            Source = "自定义坐标",
        };

        await Weather.SaveLocationAsync(location);
        ShowStatus($"已切换到 {location.DisplayName}（{location.Coordinates}）", isError: false);
    }

    private async Task ResetAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync("恢复默认设置", "将恢复默认主题、日历与天气设置，并回到北京天气。是否继续？", "恢复默认");
        if (!confirmed)
        {
            return;
        }

        await _settings.ResetAsync();
        LoadFromSettings();
        UpdateAccentPreview();
        ShowStatus("已恢复默认设置", isError: false);
    }

    private void LoadFromSettings()
    {
        var settings = _settings.Settings;
        SyncThemeFlags(settings.Appearance.Theme);
        SyncAccentFlags(settings.Appearance.AccentMode);
        AccentHex = settings.Appearance.AccentColor;

        IsMondayFirst = settings.Calendar.FirstDayOfWeek == DayOfWeek.Monday;
        IsSundayFirst = settings.Calendar.FirstDayOfWeek == DayOfWeek.Sunday;
        ShowLunar = settings.Calendar.ShowLunar;

        IsCelsius = settings.Weather.Unit == TemperatureUnit.Celsius;
        IsFahrenheit = settings.Weather.Unit == TemperatureUnit.Fahrenheit;
        SyncRefreshFlags(settings.Weather.RefreshMinutes);
        SyncCoordinatesFromWeather();

        OnPropertyChanged(nameof(ThemeIndex));
        OnPropertyChanged(nameof(AccentModeIndex));
        OnPropertyChanged(nameof(FirstDayIndex));
        OnPropertyChanged(nameof(UnitIndex));
        OnPropertyChanged(nameof(RefreshIndex));
    }

    private void SyncCoordinatesFromWeather()
    {
        LatitudeText = Weather.Location.Latitude.ToString("0.####", CultureInfo.InvariantCulture);
        LongitudeText = Weather.Location.Longitude.ToString("0.####", CultureInfo.InvariantCulture);
    }

    private void SyncThemeFlags(ThemeMode mode)
    {
        IsThemeSystem = mode == ThemeMode.System;
        IsThemeLight = mode == ThemeMode.Light;
        IsThemeDark = mode == ThemeMode.Dark;
        OnPropertyChanged(nameof(ThemeIndex));
    }

    private void SyncAccentFlags(AccentMode mode)
    {
        IsAccentSystem = mode == AccentMode.System;
        IsAccentCustom = mode == AccentMode.Custom;
        OnPropertyChanged(nameof(AccentModeIndex));
    }

    private void SyncRefreshFlags(int minutes)
    {
        IsRefresh15 = minutes == 15;
        IsRefresh30 = minutes == 30;
        IsRefresh60 = minutes == 60;
        IsRefreshOff = minutes == 0;
        OnPropertyChanged(nameof(RefreshIndex));
    }

    private void UpdateAccentPreview()
    {
        OnPropertyChanged(nameof(AccentSummaryText));
        var color = ThemeManager.Current.ActualAccentColor;
        if (_settings.Settings.Appearance.AccentMode == AccentMode.Custom &&
            ThemeService.TryParseColor(_settings.Settings.Appearance.AccentColor, out var custom))
        {
            color = custom;
        }

        var brush = new SolidColorBrush(color);
        brush.Freeze();
        AccentPreviewBrush = brush;
    }

    private void OnPaletteUpdated(object? sender, EventArgs e)
    {
        if (_settings.Settings.Appearance.AccentMode == AccentMode.System)
        {
            UpdateAccentPreview();
        }
    }

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        if (e.AppearanceChanged || e.CalendarChanged || e.WeatherChanged)
        {
            LoadFromSettings();
        }
    }

    private void ShowStatus(string message, bool isError)
    {
        StatusMessage = message;
        IsStatusError = isError;
        HasStatus = true;
        _statusTimer.Stop();
        _statusTimer.Start();
    }

    private static string GetVersion()
    {
        var assembly = Assembly.GetEntryAssembly() ?? typeof(SettingsViewModel).Assembly;
        var version = assembly.GetName().Version;
        return version is null ? "1.0" : $"{version.Major}.{version.Minor}.{version.Build}";
    }

    public void Dispose()
    {
        _statusTimer.Stop();
        _settings.Changed -= OnSettingsChanged;
        if (_theme is ThemeService themeService)
        {
            themeService.PaletteUpdated -= OnPaletteUpdated;
        }
    }
}
