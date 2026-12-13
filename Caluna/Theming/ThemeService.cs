using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Caluna.Core.Abstractions;
using Caluna.Core.Models;
using Caluna.Core.Settings;
using iNKORE.UI.WPF.Modern;
using ThemeMode = Caluna.Core.Models.ThemeMode;

namespace Caluna.Desktop.Theming;

/// <summary>
/// 实现主题切换：同步 iNKORE 的主题/强调色，并把整套 <c>Caluna.Brush.*</c> 画刷写入应用程序资源。
/// 界面全部通过 <c>DynamicResource</c> 引用这些键，因此切换主题时无需重建界面。
/// </summary>
public sealed class ThemeService : IThemeService
{
    private static readonly Color FallbackAccent = Color.FromRgb(0x00, 0x67, 0xC0);

    private readonly ISettingsService _settings;

    public ThemeService(ISettingsService settings)
    {
        _settings = settings;
        _settings.Changed += OnSettingsChanged;
    }

    /// <summary>画刷集合被重建后触发，供需要重绘图元的组件订阅。</summary>
    public event EventHandler? PaletteUpdated;

    public AppearanceSettings Current => _settings.Settings.Appearance;

    public void Apply(AppearanceSettings appearance)
    {
        var requested = appearance.Theme;

        ThemeManager.Current.ApplicationTheme = requested switch
        {
            ThemeMode.Dark => ApplicationTheme.Dark,
            ThemeMode.Light => ApplicationTheme.Light,
            _ => null,
        };

        var accent = ResolveAccent(appearance);
        ThemeManager.Current.AccentColor = accent;

        // 不依赖 ActualApplicationTheme：该值在运行时切换后可能还停留在旧主题，
        // 直接用设置值决定画刷，避免界面出现“浅色背景 + 深色控件”的错位。
        var isDark = requested switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            _ => IsSystemDark(),
        };

        UpdatePalette(isDark, accent);
    }

    public ThemeMode ResolveTheme(ThemeMode mode) => mode switch
    {
        ThemeMode.System => IsSystemDark() ? ThemeMode.Dark : ThemeMode.Light,
        _ => mode,
    };

    /// <summary>按当前系统主题与强调色重建画刷。</summary>
    public void UpdatePalette()
    {
        var accent = ThemeManager.Current.ActualAccentColor;
        if (accent.A == 0)
        {
            accent = FallbackAccent;
        }

        UpdatePalette(IsSystemDark(), accent);
    }

    private void UpdatePalette(bool isDark, Color accent)
    {
        foreach (var (key, color) in Palette.Create(isDark, accent))
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            Application.Current.Resources[key] = brush;
        }

        PaletteUpdated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>设置由后台线程保存后触发，必须切回 UI 线程再改主题资源。</summary>
    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        if (!e.AppearanceChanged)
        {
            return;
        }

        var appearance = e.Current.Appearance;
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(new Action(() => Apply(appearance)), DispatcherPriority.Normal);
            return;
        }

        Apply(appearance);
    }

    private static Color ResolveAccent(AppearanceSettings appearance)
    {
        if (appearance.AccentMode == AccentMode.Custom &&
            TryParseColor(appearance.AccentColor, out var custom))
        {
            return custom;
        }

        var system = ThemeManager.Current.ActualAccentColor;
        return system.A == 0 ? FallbackAccent : system;
    }

    private static bool IsSystemDark()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int light)
            {
                return light == 0;
            }
        }
        catch
        {
            // 注册表不可读时退回 iNKORE 的判断。
        }

        return ThemeManager.Current.ActualApplicationTheme == ApplicationTheme.Dark;
    }

    public static bool TryParseColor(string? text, out Color color)
    {
        color = FallbackAccent;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var value = text.Trim();
        if (!value.StartsWith('#'))
        {
            value = "#" + value;
        }

        // 允许 8 位（丢弃 alpha）或 6 位 RGB。
        if (value.Length == 9)
        {
            value = "#" + value[3..];
        }

        if (value.Length != 7 ||
            !byte.TryParse(value[1..3], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r) ||
            !byte.TryParse(value[3..5], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g) ||
            !byte.TryParse(value[5..7], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
        {
            return false;
        }

        color = Color.FromRgb(r, g, b);
        return true;
    }

    public static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";
}
