using Caluna.Core.Models;

namespace Caluna.Core.Abstractions;

/// <summary>主题应用服务。由界面层实现（修改 WPF 资源字典）。</summary>
public interface IThemeService
{
    /// <summary>当前生效的外观设置。</summary>
    AppearanceSettings Current { get; }

    /// <summary>应用外观设置。</summary>
    void Apply(AppearanceSettings settings);

    /// <summary>解析出实际生效的主题（将“跟随系统”转换为明/暗）。</summary>
    ThemeMode ResolveTheme(ThemeMode mode);
}

/// <summary>设备定位服务。</summary>
public interface ILocationService
{
    /// <summary>当前设备是否具备定位能力。</summary>
    bool IsSupported { get; }

    /// <summary>获取当前位置；失败时抛出 <see cref="InvalidOperationException"/> 并给出可读原因。</summary>
    Task<GeoPosition> GetCurrentLocationAsync(CancellationToken cancellationToken = default);
}
