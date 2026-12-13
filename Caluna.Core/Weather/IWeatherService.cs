using Caluna.Core.Models;

namespace Caluna.Core.Weather;

/// <summary>
/// 天气服务契约。实现方负责网络与 JSON 解析，UI 只消费领域模型。
/// </summary>
public interface IWeatherService
{
    /// <summary>数据源名称。</summary>
    string ProviderName { get; }

    /// <summary>
    /// 获取指定位置的天气。失败时返回带 <see cref="WeatherSnapshot.Error"/> 的快照，不抛网络异常。
    /// </summary>
    Task<WeatherSnapshot> GetWeatherAsync(WeatherLocation location, CancellationToken cancellationToken = default);

    /// <summary>按名称搜索城市；失败时返回空列表。</summary>
    Task<IReadOnlyList<CityCandidate>> SearchCitiesAsync(string query, CancellationToken cancellationToken = default);

    /// <summary>坐标反查城市；失败时返回 null。</summary>
    Task<WeatherLocation?> ReverseGeocodeAsync(GeoPosition position, CancellationToken cancellationToken = default);
}

/// <summary>天气缓存契约（内存或磁盘实现）。</summary>
public interface IWeatherCache
{
    Task<WeatherSnapshot?> ReadAsync(WeatherLocation location, CancellationToken cancellationToken = default);

    Task WriteAsync(WeatherSnapshot snapshot, CancellationToken cancellationToken = default);

    void Clear(WeatherLocation location);
}
