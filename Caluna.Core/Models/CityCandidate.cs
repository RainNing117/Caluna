namespace Caluna.Core.Models;

/// <summary>
/// 城市搜索结果 / 坐标反查结果。
/// </summary>
public sealed record CityCandidate
{
    /// <summary>城市名称，例如“上海”。</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>省份或直辖市，例如“上海”。</summary>
    public string Province { get; init; } = string.Empty;

    /// <summary>区县，可能为空。</summary>
    public string District { get; init; } = string.Empty;

    /// <summary>小米位置标识（locationKey）。</summary>
    public string LocationKey { get; init; } = string.Empty;

    public double Latitude { get; init; }

    public double Longitude { get; init; }

    /// <summary>列表主标题：省份与城市不重复时显示“省 · 市”。</summary>
    public string DisplayName =>
        string.IsNullOrWhiteSpace(Province) || Province == Name ? Name : $"{Province} · {Name}";

    /// <summary>列表副标题：区县与坐标。</summary>
    public string Detail => string.IsNullOrWhiteSpace(District)
        ? Coordinates
        : $"{District} · {Coordinates}";

    public string Coordinates => $"{Latitude:F4}, {Longitude:F4}";

    /// <summary>转换为可持久化的位置对象。</summary>
    public WeatherLocation ToLocation(string source = "手动选择") => new()
    {
        Name = string.IsNullOrWhiteSpace(Name) ? "北京" : Name,
        Province = Province ?? string.Empty,
        District = District ?? string.Empty,
        LocationKey = LocationKey ?? string.Empty,
        Latitude = Latitude,
        Longitude = Longitude,
        Source = source,
    };
}
