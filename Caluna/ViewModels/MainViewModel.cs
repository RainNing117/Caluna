using Caluna.Desktop.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Caluna.Desktop.ViewModels;

/// <summary>主窗口视图模型：页面导航与应用初始化。</summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    public MainViewModel(CalendarViewModel calendar, WeatherViewModel weather, SettingsViewModel settings)
    {
        Calendar = calendar;
        Weather = weather;
        Settings = settings;
    }

    public CalendarViewModel Calendar { get; }

    public WeatherViewModel Weather { get; }

    public SettingsViewModel Settings { get; }

    /// <summary>当前页标识：calendar / weather / settings。</summary>
    [ObservableProperty]
    private string activePage = "calendar";

    public bool IsCalendarActive => ActivePage == "calendar";

    public bool IsWeatherActive => ActivePage == "weather";

    public bool IsSettingsActive => ActivePage == "settings";

    partial void OnActivePageChanged(string value)
    {
        OnPropertyChanged(nameof(IsCalendarActive));
        OnPropertyChanged(nameof(IsWeatherActive));
        OnPropertyChanged(nameof(IsSettingsActive));
    }

    public void Navigate(string? page)
    {
        if (page is "calendar" or "weather" or "settings")
        {
            ActivePage = page;
        }
    }

    public async Task InitializeAsync()
    {
        await Weather.InitializeAsync();
    }

    public void Dispose()
    {
        Calendar.Dispose();
        Weather.Dispose();
        Settings.Dispose();
    }
}
