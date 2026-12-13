namespace Caluna.Core.Infrastructure;

/// <summary>
/// 应用使用的本地路径，统一位于 %LOCALAPPDATA%\Caluna 下。
/// </summary>
public static class AppPaths
{
    private static readonly Lazy<string> RootLazy = new(() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Caluna"));

    public static string RootDirectory => RootLazy.Value;

    public static string SettingsFile => Path.Combine(RootDirectory, "settings.json");

    public static string CacheDirectory => Path.Combine(RootDirectory, "cache");

    public static string LogDirectory => Path.Combine(RootDirectory, "logs");

    public static string LogFile => Path.Combine(LogDirectory, "caluna.log");

    /// <summary>确保所有目录存在。</summary>
    public static void EnsureCreated()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(CacheDirectory);
        Directory.CreateDirectory(LogDirectory);
    }
}
