using Caluna.Core.Infrastructure;
using Caluna.Core.Models;

namespace Caluna.Core.Settings;

/// <summary>设置变更事件参数。</summary>
public sealed class SettingsChangedEventArgs : EventArgs
{
    public SettingsChangedEventArgs(AppSettings previous, AppSettings current)
    {
        Previous = previous;
        Current = current;
    }

    public AppSettings Previous { get; }

    public AppSettings Current { get; }

    /// <summary>外观相关设置是否发生变化。</summary>
    public bool AppearanceChanged =>
        Previous.Appearance.Theme != Current.Appearance.Theme ||
        Previous.Appearance.AccentMode != Current.Appearance.AccentMode ||
        !string.Equals(Previous.Appearance.AccentColor, Current.Appearance.AccentColor, StringComparison.OrdinalIgnoreCase);

    /// <summary>周起始日是否变化。</summary>
    public bool CalendarChanged =>
        Previous.Calendar.FirstDayOfWeek != Current.Calendar.FirstDayOfWeek ||
        Previous.Calendar.ShowLunar != Current.Calendar.ShowLunar;

    /// <summary>天气相关设置是否变化。</summary>
    public bool WeatherChanged =>
        Previous.Weather.Unit != Current.Weather.Unit ||
        Previous.Weather.RefreshMinutes != Current.Weather.RefreshMinutes ||
        !Previous.Weather.Location.Equals(Current.Weather.Location);
}

/// <summary>
/// 设置服务：负责设置的读取、保存与变更通知。
/// </summary>
public interface ISettingsService
{
    /// <summary>当前生效的设置对象（修改后需调用 SaveAsync 才会持久化）。</summary>
    AppSettings Settings { get; }

    /// <summary>设置文件所在路径。</summary>
    string SettingsPath { get; }

    /// <summary>设置发生变化时触发。</summary>
    event EventHandler<SettingsChangedEventArgs>? Changed;

    /// <summary>从磁盘加载设置；文件不存在或损坏时使用默认值。</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>保存当前设置。</summary>
    Task SaveAsync(CancellationToken cancellationToken = default);

    /// <summary>在锁内修改设置、持久化并触发变更通知。</summary>
    Task UpdateAsync(Action<AppSettings> mutate, CancellationToken cancellationToken = default);

    /// <summary>把设置恢复为默认值。</summary>
    Task ResetAsync(CancellationToken cancellationToken = default);
}
