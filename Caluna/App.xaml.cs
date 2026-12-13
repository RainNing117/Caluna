using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Caluna.Core.Abstractions;
using Caluna.Core.Calendar;
using Caluna.Core.Infrastructure;
using Caluna.Core.Settings;
using Caluna.Core.Weather;
using Caluna.Desktop.Services;
using Caluna.Desktop.Theming;
using Caluna.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Caluna.Desktop;

/// <summary>应用入口：组合依赖、加载设置、应用主题并显示主窗口。</summary>
public partial class App : Application
{
    public static ServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 远程桌面或驱动异常时，可通过 CALUNARENDER=software 强制 WPF 软件渲染。
        var renderMode = Environment.GetEnvironmentVariable("CALUNARENDER");
        if (renderMode is not null && renderMode.Equals("software", StringComparison.OrdinalIgnoreCase))
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        }

        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        var settings = Services.GetRequiredService<ISettingsService>();
        settings.LoadAsync().GetAwaiter().GetResult();

        Services.GetRequiredService<IThemeService>().Apply(settings.Settings.Appearance);

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var window = Services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();

        // 窗口出现后再拉取天气，避免启动被网络阻塞。
        var viewModel = Services.GetRequiredService<MainViewModel>();
        _ = viewModel.InitializeAsync().ContinueWith(
            task =>
            {
                if (task.Exception is not null)
                {
                    TryLog(task.Exception);
                }
            },
            TaskScheduler.Default);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (Services is not null)
        {
            Services.GetService<MainViewModel>()?.Dispose();
            Services.Dispose();
        }

        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ISettingsService>(_ => new SettingsService());
        services.AddSingleton<ILunarCalendarService, LunarCalendarService>();
        services.AddSingleton<IHolidayService, HolidayService>();
        services.AddSingleton<ICalendarService, CalendarService>();
        services.AddSingleton<IWeatherCache>(_ => new WeatherCacheStore());
        services.AddSingleton<IWeatherService>(_ => new XiaomiWeatherService());
        services.AddSingleton<ILocationService, LocationService>();

        services.AddSingleton<ThemeService>();
        services.AddSingleton<IThemeService>(sp => sp.GetRequiredService<ThemeService>());
        services.AddSingleton<DialogService>();

        services.AddSingleton<CalendarViewModel>();
        services.AddSingleton<WeatherViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<MainViewModel>();

        services.AddSingleton<MainWindow>();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        TryLog(e.Exception);
        MessageBox.Show(
            $"应用遇到未处理的错误：\n\n{e.Exception.Message}",
            "Caluna",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void TryLog(Exception exception)
    {
        try
        {
            var path = Path.Combine(AppPaths.LogDirectory, "crash.log");
            Directory.CreateDirectory(AppPaths.LogDirectory);
            File.AppendAllText(path, $"[{DateTimeOffset.Now:O}] {exception}\n\n");
        }
        catch
        {
            // 日志失败不影响主流程。
        }
    }
}
