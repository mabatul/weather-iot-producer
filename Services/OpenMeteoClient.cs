using System.Text.Json;
using WeatherProducer.Models;

namespace WeatherProducer.Services;

public record CityConfig(string Name, string SensorId, double Lat, double Lon);

public class OpenMeteoClient
{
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

    public IReadOnlyList<CityConfig> GetCities() => Cities;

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
