using System.Text.Json;
using WeatherProducer.Models;

namespace WeatherProducer.Services;

/// <summary>Static configuration for a simulated sensor: display name, id and coordinates.</summary>
public record CityConfig(string Name, string SensorId, double Lat, double Lon);

/// <summary>
/// Fetches current weather data from the free Open-Meteo API for a fixed set
/// of 10 hardcoded cities, each acting as a simulated IoT sensor location.
/// </summary>
public class OpenMeteoClient
{
    // Hardcoded set of simulated sensors; adding a city here is the only
    // change needed to introduce a new sensor into the pipeline.
    private static readonly CityConfig[] Cities =
    [
        new("Miami",     "sensor-mia", 25.7617,  -80.1918),
        new("Berlin",    "sensor-ber", 52.5200,   13.4050),
        new("Tokyo",     "sensor-tyo", 35.6762,  139.6503),
        new("Sydney",    "sensor-syd", -33.8688, 151.2093),
        new("Bogota",    "sensor-bog",  4.7110,  -74.0721),
        new("Cairo",     "sensor-cai", 30.0444,   31.2357),
        new("Mumbai",    "sensor-bom", 19.0760,   72.8777),
        new("Toronto",   "sensor-yyz", 43.6532,  -79.3832),
        new("London",    "sensor-lhr", 51.5074,   -0.1278),
        new("Singapore", "sensor-sin",  1.3521,  103.8198),
    ];

    private readonly HttpClient _http;
    private readonly ILogger<OpenMeteoClient> _logger;

    public OpenMeteoClient(HttpClient http, ILogger<OpenMeteoClient> logger)
    {
        _http   = http;
        _logger = logger;
    }

    /// <summary>Returns the fixed list of simulated sensor/city configurations.</summary>
    public IReadOnlyList<CityConfig> GetCities() => Cities;

    /// <summary>
    /// Fetches current weather for a single city from Open-Meteo (metric units,
    /// wind speed in m/s). Transient failures are retried up to 3 times with
    /// exponential backoff (2s, 4s, 8s); after the 3rd failure this returns
    /// <c>null</c> instead of throwing, so the caller can skip that city for
    /// this cycle without aborting the rest of the batch.
    /// </summary>
    public async Task<SensorReading?> FetchAsync(CityConfig city, CancellationToken ct)
    {
        var url = $"https://api.open-meteo.com/v1/forecast" +
                  $"?latitude={city.Lat}&longitude={city.Lon}" +
                  $"&current=temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m" +
                  $"&wind_speed_unit=ms";

        int attempt = 0;
        while (true)
        {
            try
            {
                var response = await _http.GetStringAsync(url, ct);
                using var doc = JsonDocument.Parse(response);

                var current = doc.RootElement.GetProperty("current");

                return new SensorReading(
                    SensorId:            city.SensorId,
                    City:                city.Name,
                    Latitude:            city.Lat,
                    Longitude:           city.Lon,
                    Temperature:         current.GetProperty("temperature_2m").GetDouble(),
                    ApparentTemperature: current.GetProperty("apparent_temperature").GetDouble(),
                    Humidity:            current.GetProperty("relative_humidity_2m").GetDouble(),
                    WindSpeed:           current.GetProperty("wind_speed_10m").GetDouble(),
                    Timestamp:           current.GetProperty("time").GetString()!
                );
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // A real shutdown request, not a transient failure - propagate
                // immediately instead of retrying with backoff, which would
                // otherwise delay a clean shutdown by several seconds.
                throw;
            }
            catch (Exception ex) when (attempt < 3)
            {
                attempt++;
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt));
                _logger.LogWarning(ex, "fetch failed for {City}, retry {Attempt} in {Delay}s",
                    city.Name, attempt, delay.TotalSeconds);
                await Task.Delay(delay, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "giving up on {City} after 3 retries", city.Name);
                return null;
            }
        }
    }
}
