using System.Globalization;
using System.Net.Http;
using Caluna.Core.Models;

namespace Caluna.Core.Weather;

/// <summary>
/// 小米天气（weatherapi.market.xiaomi.com）数据源。
/// 该接口要求固定的 appKey/sign 参数，返回中文天气数据、逐小时与逐日预报。
/// </summary>
public sealed class XiaomiWeatherService : IWeatherService, IDisposable
{
    private const string Endpoint = "https://weatherapi.market.xiaomi.com/wtr-v3/weather/all";
    private const string LocationEndpoint = "https://weatherapi.market.xiaomi.com/wtr-v3/location/city";
    private const string AppKey = "weather20151024";
    private const string Sign = "zUFJoAR2ZVrDy1vF3D07";

    private readonly HttpClient _httpClient;
    private readonly bool _ownsClient;

    public XiaomiWeatherService()
        : this(new HttpClient { Timeout = TimeSpan.FromSeconds(12) }, ownsClient: true)
    {
    }

    public XiaomiWeatherService(HttpClient httpClient, bool ownsClient = false)
    {
        _httpClient = httpClient;
        _ownsClient = ownsClient;
        if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Caluna/1.0 (Windows)");
        }
    }

    /// <inheritdoc />
    public string ProviderName => "小米天气";

    /// <inheritdoc />
    public async Task<WeatherSnapshot> GetWeatherAsync(WeatherLocation location, CancellationToken cancellationToken = default)
    {
        var uri = BuildUri(location);
        var fetchedAt = DateTimeOffset.Now;

        try
        {
            using var response = await _httpClient.GetAsync(uri, HttpCompletionOption.ResponseContentRead, cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return Error(location, fetchedAt, $"天气服务返回 {(int)response.StatusCode}");
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(json))
            {
                return Error(location, fetchedAt, "天气服务返回了空数据");
            }

            var snapshot = XiaomiWeatherParser.Parse(json, location, fetchedAt);
            return snapshot.HasData
                ? snapshot
                : Error(location, fetchedAt, "天气数据不完整");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Error(location, fetchedAt, "天气服务响应超时");
        }
        catch (HttpRequestException)
        {
            return Error(location, fetchedAt, "无法连接到天气服务");
        }
        catch (System.Text.Json.JsonException)
        {
            return Error(location, fetchedAt, "天气数据格式无法解析");
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CityCandidate>> SearchCitiesAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Array.Empty<CityCandidate>();
        }

        var uri = new Uri(
            $"{LocationEndpoint}/search?name={Uri.EscapeDataString(query.Trim())}&locale=zh_cn",
            UriKind.Absolute);
        try
        {
            var json = await GetStringAsync(uri, cancellationToken).ConfigureAwait(false);
            return json is null ? Array.Empty<CityCandidate>() : XiaomiCityParser.ParseCities(json);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Array.Empty<CityCandidate>();
        }
        catch (HttpRequestException)
        {
            return Array.Empty<CityCandidate>();
        }
        catch (System.Text.Json.JsonException)
        {
            return Array.Empty<CityCandidate>();
        }
    }

    /// <inheritdoc />
    public async Task<WeatherLocation?> ReverseGeocodeAsync(GeoPosition position, CancellationToken cancellationToken = default)
    {
        var longitude = position.Longitude.ToString("0.####", CultureInfo.InvariantCulture);
        var latitude = position.Latitude.ToString("0.####", CultureInfo.InvariantCulture);
        var uri = new Uri(
            $"{LocationEndpoint}/geo?longitude={longitude}&latitude={latitude}&locale=zh_cn",
            UriKind.Absolute);
        try
        {
            var json = await GetStringAsync(uri, cancellationToken).ConfigureAwait(false);
            var candidate = json is null ? null : XiaomiCityParser.ParseCity(json);
            if (candidate is { Latitude: 0, Longitude: 0 })
            {
                // 接口未返回坐标时使用定位坐标，避免把城市放到 (0,0)。
                candidate = candidate with { Latitude = position.Latitude, Longitude = position.Longitude };
            }

            return candidate?.ToLocation("当前位置");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    private async Task<string?> GetStringAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(uri, HttpCompletionOption.ResponseContentRead, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(json) ? null : json;
    }

    private static Uri BuildUri(WeatherLocation location)
    {
        var latitude = location.Latitude.ToString("0.####", CultureInfo.InvariantCulture);
        var longitude = location.Longitude.ToString("0.####", CultureInfo.InvariantCulture);
        var query =
            $"latitude={latitude}&longitude={longitude}&locale=zh_cn&isGlobal=false" +
            $"&appKey={AppKey}&sign={Sign}&isLocation=true";
        return new Uri($"{Endpoint}?{query}", UriKind.Absolute);
    }

    private static WeatherSnapshot Error(WeatherLocation location, DateTimeOffset fetchedAt, string message) => new()
    {
        Location = location,
        UpdatedAt = fetchedAt,
        Error = message,
    };

    public void Dispose()
    {
        if (_ownsClient)
        {
            _httpClient.Dispose();
        }
    }
}
