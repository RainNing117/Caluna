using System.Windows.Media;

namespace Caluna.Desktop.Theming;

/// <summary>主题画刷的键名。所有界面颜色都通过这里的动态资源取得，避免硬编码颜色。</summary>
internal static class PaletteKeys
{
    public const string AppChrome = "Caluna.Brush.AppChrome";
    public const string Surface = "Caluna.Brush.Surface";
    public const string SurfaceSubtle = "Caluna.Brush.SurfaceSubtle";
    public const string SurfaceHover = "Caluna.Brush.SurfaceHover";
    public const string Border = "Caluna.Brush.Border";
    public const string Divider = "Caluna.Brush.Divider";
    public const string TextPrimary = "Caluna.Brush.TextPrimary";
    public const string TextSecondary = "Caluna.Brush.TextSecondary";
    public const string TextTertiary = "Caluna.Brush.TextTertiary";
    public const string Accent = "Caluna.Brush.Accent";
    public const string AccentHover = "Caluna.Brush.AccentHover";
    public const string AccentPressed = "Caluna.Brush.AccentPressed";
    public const string AccentSoft = "Caluna.Brush.AccentSoft";
    public const string OnAccent = "Caluna.Brush.OnAccent";
    public const string RestDay = "Caluna.Brush.RestDay";
    public const string Danger = "Caluna.Brush.Danger";
    public const string Success = "Caluna.Brush.Success";
    public const string Warning = "Caluna.Brush.Warning";
    public const string BadgeBackground = "Caluna.Brush.BadgeBackground";
    public const string WorkdayBadgeBackground = "Caluna.Brush.WorkdayBadgeBackground";
    public const string CellHover = "Caluna.Brush.CellHover";
}

/// <summary>根据明暗主题与强调色生成整套画刷。</summary>
internal static class Palette
{
    public static IReadOnlyDictionary<string, Color> Create(bool isDark, Color accent)
    {
        // 深色主题下系统默认蓝偏暗，提亮以保证在深色背景上的可读性。
        var effectiveAccent = isDark ? Lighten(accent, 0.22) : accent;
        var onAccent = Luminance(effectiveAccent) > 0.55
            ? Color.FromRgb(0x1A, 0x1A, 0x1A)
            : Colors.White;

        var textPrimary = isDark
            ? Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF)
            : Color.FromArgb(0xE4, 0x00, 0x00, 0x00);
        var textSecondary = isDark
            ? Color.FromArgb(0xB3, 0xFF, 0xFF, 0xFF)
            : Color.FromArgb(0x99, 0x00, 0x00, 0x00);
        var textTertiary = isDark
            ? Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF)
            : Color.FromArgb(0x66, 0x00, 0x00, 0x00);

        var colors = new Dictionary<string, Color>
        {
            [PaletteKeys.AppChrome] = isDark
                ? Color.FromArgb(0xCC, 0x1B, 0x1B, 0x1B)
                : Color.FromArgb(0xCC, 0xF7, 0xF7, 0xF7),
            [PaletteKeys.Surface] = isDark
                ? Color.FromArgb(0xF0, 0x2B, 0x2B, 0x2B)
                : Color.FromArgb(0xF2, 0xFF, 0xFF, 0xFF),
            [PaletteKeys.SurfaceSubtle] = isDark
                ? Color.FromArgb(0x0F, 0xFF, 0xFF, 0xFF)
                : Color.FromArgb(0x08, 0x00, 0x00, 0x00),
            [PaletteKeys.SurfaceHover] = isDark
                ? Color.FromArgb(0x17, 0xFF, 0xFF, 0xFF)
                : Color.FromArgb(0x0F, 0x00, 0x00, 0x00),
            [PaletteKeys.Border] = isDark
                ? Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)
                : Color.FromArgb(0x1A, 0x00, 0x00, 0x00),
            [PaletteKeys.Divider] = isDark
                ? Color.FromArgb(0x10, 0xFF, 0xFF, 0xFF)
                : Color.FromArgb(0x0F, 0x00, 0x00, 0x00),
            [PaletteKeys.TextPrimary] = textPrimary,
            [PaletteKeys.TextSecondary] = textSecondary,
            [PaletteKeys.TextTertiary] = textTertiary,
            [PaletteKeys.Accent] = effectiveAccent,
            [PaletteKeys.AccentHover] = isDark ? Lighten(effectiveAccent, 0.12) : Darken(effectiveAccent, 0.10),
            [PaletteKeys.AccentPressed] = isDark ? Lighten(effectiveAccent, 0.22) : Darken(effectiveAccent, 0.22),
            [PaletteKeys.AccentSoft] = WithAlpha(effectiveAccent, isDark ? (byte)0x38 : (byte)0x24),
            [PaletteKeys.OnAccent] = onAccent,
            [PaletteKeys.RestDay] = isDark
                ? Color.FromRgb(0xE8, 0x8E, 0x92)
                : Color.FromRgb(0xC4, 0x2B, 0x1C),
            [PaletteKeys.Danger] = isDark
                ? Color.FromRgb(0xE8, 0x8E, 0x92)
                : Color.FromRgb(0xC4, 0x2B, 0x1C),
            [PaletteKeys.Success] = isDark
                ? Color.FromRgb(0x6C, 0xCB, 0x5F)
                : Color.FromRgb(0x0F, 0x7B, 0x0F),
            [PaletteKeys.Warning] = isDark
                ? Color.FromRgb(0xF0, 0xC1, 0x5B)
                : Color.FromRgb(0x9D, 0x5D, 0x00),
            [PaletteKeys.BadgeBackground] = isDark
                ? Color.FromArgb(0x33, 0xC4, 0x2B, 0x1C)
                : Color.FromArgb(0x26, 0xC4, 0x2B, 0x1C),
            [PaletteKeys.WorkdayBadgeBackground] = isDark
                ? Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF)
                : Color.FromArgb(0x1F, 0x00, 0x00, 0x00),
            [PaletteKeys.CellHover] = isDark
                ? Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF)
                : Color.FromArgb(0x0D, 0x00, 0x00, 0x00),
        };

        return colors;
    }

    private static Color WithAlpha(Color color, byte alpha) =>
        Color.FromArgb(alpha, color.R, color.G, color.B);

    private static Color Lighten(Color color, double amount)
    {
        var t = Math.Clamp(amount, 0, 1);
        byte Channel(byte value) => (byte)Math.Round(value + (255 - value) * t);
        return Color.FromArgb(color.A, Channel(color.R), Channel(color.G), Channel(color.B));
    }

    private static Color Darken(Color color, double amount)
    {
        var t = 1 - Math.Clamp(amount, 0, 1);
        return Color.FromArgb(color.A, (byte)Math.Round(color.R * t), (byte)Math.Round(color.G * t), (byte)Math.Round(color.B * t));
    }

    /// <summary>相对亮度（sRGB 加权），用于决定强调色上的文字颜色。</summary>
    public static double Luminance(Color color) =>
        (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255d;
}
