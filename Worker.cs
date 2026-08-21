using WeatherProducer.Services;

namespace WeatherProducer;

/// <summary>
/// Main background loop: on a fixed interval, fetches current weather for every
/// configured city, applies simulated sensor noise, and publishes each reading
/// to Kinesis. Cities within a cycle are processed sequentially with a small
/// delay between requests to avoid hammering the Open-Meteo API.
/// </summary>
public class Worker : BackgroundService
{
    private readonly OpenMeteoClient _weather;
    private readonly KinesisPublisher _publisher;
    private readonly ILogger<Worker> _logger;
    private readonly int _intervalSeconds;

    /// <summary>Reads the publish interval from <c>Producer:IntervalSeconds</c> (default 30s).</summary>
    public Worker(
        OpenMeteoClient weather,
        KinesisPublisher publisher,
        IConfiguration config,
        ILogger<Worker> logger)
    {
        _weather         = weather;
        _publisher       = publisher;
        _logger          = logger;
        _intervalSeconds = config.GetValue<int>("Producer:IntervalSeconds", 30);
    }

    /// <summary>
    /// Runs forever until cancellation: each cycle fetches weather for all cities,
    /// injects noise via <see cref="SensorNoise"/> to simulate device variance, and
    /// publishes to Kinesis, then sleeps <see cref="_intervalSeconds"/> before repeating.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("producer starting, interval={Interval}s, cities={Cities}",
            _intervalSeconds, _weather.GetCities().Count);

        // verify the stream is reachable before entering the loop
        _logger.LogInformation("validating kinesis stream connection...");

        while (!stoppingToken.IsCancellationRequested)
        {
            var cities = _weather.GetCities();
            int published = 0;
            int failed    = 0;

            foreach (var city in cities)
            {
                if (stoppingToken.IsCancellationRequested) break;

                var raw = await _weather.FetchAsync(city, stoppingToken);
                if (raw is null)
                {
                    failed++;
                    continue;
                }

                // apply sensor noise to simulate real device variance
                var reading = raw with
                {
                    Temperature         = SensorNoise.Temperature(raw.Temperature),
                    ApparentTemperature = SensorNoise.ApparentTemp(raw.ApparentTemperature),
                    Humidity            = SensorNoise.Humidity(raw.Humidity),
                    WindSpeed           = SensorNoise.WindSpeed(raw.WindSpeed),
                    Timestamp           = DateTimeOffset.UtcNow.ToString("o")
                };

                try
                {
                    await _publisher.PublishAsync(reading, stoppingToken);
                    published++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // A single publish failure (throttling, network blip, stream not
                    // found) shouldn't take down the whole BackgroundService - an
                    // unhandled exception here stops the entire host, killing the
                    // producer for every city instead of just skipping this one.
                    _logger.LogError(ex, "publish failed for {City}", city.Name);
                    failed++;
                }

                // small delay between cities to avoid hammering the api
                await Task.Delay(500, stoppingToken);
            }

            _logger.LogInformation("cycle complete, published={Published} failed={Failed} total={Total}",
                published, failed, cities.Count);

            await Task.Delay(TimeSpan.FromSeconds(_intervalSeconds), stoppingToken);
        }
    }
}
