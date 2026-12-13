using System.Globalization;
using System.Text.Json;
using Caluna.Core.Infrastructure;
using Caluna.Core.Models;

namespace Caluna.Core.Weather;

/// <summary>
/// 以 JSON 文件形式保存最近一次天气快照（%LOCALAPPDATA%\Caluna\cache），
/// 供断网或请求失败时展示。
/// </summary>
public sealed class WeatherCacheStore : IWeatherCache
{
    private readonly string _directory;

    public WeatherCacheStore(string? directory = null)
    {
        _directory = string.IsNullOrWhiteSpace(directory) ? AppPaths.CacheDirectory : directory;
    }

    /// <inheritdoc />
    public async Task<WeatherSnapshot?> ReadAsync(WeatherLocation location, CancellationToken cancellationToken = default)
    {
        var path = GetPath(location);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            var snapshot = JsonSerializer.Deserialize<WeatherSnapshot>(json, AppJson.Options);
            return snapshot is null ? null : snapshot with { IsFromCache = true };
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task WriteAsync(WeatherSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        try
        {
            Directory.CreateDirectory(_directory);
            var path = GetPath(snapshot.Location);
            var json = JsonSerializer.Serialize(snapshot, AppJson.Options);
            var temp = path + ".tmp";
            await File.WriteAllTextAsync(temp, json, cancellationToken).ConfigureAwait(false);
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 缓存写入失败不影响主流程。
        }
    }

    /// <inheritdoc />
    public void Clear(WeatherLocation location)
    {
        try
        {
            var path = GetPath(location);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // 忽略。
        }
    }

    private string GetPath(WeatherLocation location)
    {
        var latitude = location.Latitude.ToString("0.0000", CultureInfo.InvariantCulture).Replace('.', '_').Replace('-', 'm');
        var longitude = location.Longitude.ToString("0.0000", CultureInfo.InvariantCulture).Replace('.', '_').Replace('-', 'm');
        return Path.Combine(_directory, $"weather-{latitude}-{longitude}.json");
    }
}
