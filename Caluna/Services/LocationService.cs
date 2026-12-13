using Caluna.Core.Abstractions;
using Caluna.Core.Models;
using Windows.Devices.Geolocation;

namespace Caluna.Desktop.Services;

/// <summary>
/// 基于 Windows 定位服务（<see cref="Geolocator"/>）的实现。
/// 失败时抛出带可读原因的 <see cref="InvalidOperationException"/>，由界面层展示给用户。
/// </summary>
public sealed class LocationService : ILocationService
{
    private readonly Geolocator _geolocator = new()
    {
        DesiredAccuracyInMeters = 2000,
    };

    public bool IsSupported => true;

    public async Task<GeoPosition> GetCurrentLocationAsync(CancellationToken cancellationToken = default)
    {
        GeolocationAccessStatus access;
        try
        {
            access = await Geolocator.RequestAccessAsync().AsTask(cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "无法调用系统定位服务。请确认“设置 > 隐私和安全性 > 定位”已启用。", ex);
        }

        if (access != GeolocationAccessStatus.Allowed)
        {
            throw new InvalidOperationException(access == GeolocationAccessStatus.Denied
                ? "定位权限已被拒绝。请打开“设置 > 隐私和安全性 > 定位”，允许桌面应用访问位置后重试。"
                : "系统定位尚未开启。请打开“设置 > 隐私和安全性 > 定位”并开启定位服务后重试。");
        }

        try
        {
            var position = await _geolocator
                .GetGeopositionAsync(TimeSpan.FromMinutes(5), TimeSpan.FromSeconds(20))
                .AsTask(cancellationToken)
                .ConfigureAwait(true);

            var point = position.Coordinate.Point.Position;
            return new GeoPosition
            {
                Latitude = point.Latitude,
                Longitude = point.Longitude,
                Accuracy = position.Coordinate.Accuracy,
                Timestamp = position.Coordinate.Timestamp,
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"定位失败：{ex.Message}。请检查定位服务是否可用。", ex);
        }
    }
}
