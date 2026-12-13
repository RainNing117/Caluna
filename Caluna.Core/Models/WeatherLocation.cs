namespace Caluna.Core.Models;

/// <summary>
/// 天气查询位置。默认值为北京。
/// </summary>
public sealed record WeatherLocation
{
    private const double BeijingLatitude = 39.9042;
    private const double BeijingLongitude = 116.4074;

    /// <summary>默认城市：北京。</summary>
    public static WeatherLocation Beijing { get; } = new()
    {
        Name = "北京",
        Province = "北京",
        Latitude = BeijingLatitude,
        Longitude = BeijingLongitude,
    };

    /// <summary>城市名称，例如“北京”。</summary>
    public string Name { get; init; } = "北京";

    /// <summary>省份 / 直辖市，例如“北京”。</summary>
    public string Province { get; init; } = "北京";

    /// <summary>区县，可能为空。</summary>
    public string District { get; init; } = string.Empty;

    /// <summary>小米天气位置标识，默认城市为空字符串。</summary>
    public string LocationKey { get; init; } = string.Empty;

    public double Latitude { get; init; } = BeijingLatitude;

    public double Longitude { get; init; } = BeijingLongitude;

    /// <summary>位置来源说明，例如“默认城市”“手动选择”“当前位置”。</summary>
    public string Source { get; init; } = "默认城市";

    /// <summary>坐标显示文本，例如“39.9042, 116.4074”。</summary>
    public string Coordinates => $"{Latitude:F4}, {Longitude:F4}";

    /// <summary>区域文本：省份与城市不重复时显示“省 · 市”。</summary>
    public string DisplayName =>
        string.IsNullOrWhiteSpace(Province) || Province == Name ? Name : $"{Province} · {Name}";

    /// <summary>补充说明：区县与来源。</summary>
    public string Detail => string.IsNullOrWhiteSpace(District) ? Source : $"{District} · {Source}";

    /// <summary>是否为默认的北京坐标。</summary>
    public bool IsBeijing => Name == "北京"
                             && Math.Abs(Latitude - BeijingLatitude) < 0.0001
                             && Math.Abs(Longitude - BeijingLongitude) < 0.0001;

}
