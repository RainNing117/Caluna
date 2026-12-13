namespace Caluna.Core.Models;

/// <summary>
/// 一次地理定位结果。
/// </summary>
public sealed record GeoPosition
{
    public double Latitude { get; init; }

    public double Longitude { get; init; }

    /// <summary>定位精度（米），0 表示未知。</summary>
    public double Accuracy { get; init; }

    /// <summary>定位时间。</summary>
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;

    public string Coordinates => $"{Latitude:F4}, {Longitude:F4}";
}
