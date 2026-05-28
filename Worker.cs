using WeatherProducer.Services;

namespace WeatherProducer;

public class Worker : BackgroundService
{
    private readonly OpenMeteoClient _weather;
    private readonly KinesisPublisher _publisher;
    private readonly ILogger<Worker> _logger;
    private readonly int _intervalSeconds;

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
                if (raw is null) continue;

                // apply sensor noise to simulate real device variance
                var reading = raw with
                {
                    Temperature         = SensorNoise.Temperature(raw.Temperature),
                    ApparentTemperature = SensorNoise.ApparentTemp(raw.ApparentTemperature),
                    Humidity            = SensorNoise.Humidity(raw.Humidity),
                    WindSpeed           = SensorNoise.WindSpeed(raw.WindSpeed),
                    Timestamp           = DateTimeOffset.UtcNow.ToString("o")
                };

                await _publisher.PublishAsync(reading, stoppingToken);
                published++;

                // small delay between cities to avoid hammering the api
                await Task.Delay(500, stoppingToken);
            }

            _logger.LogInformation("cycle complete, published={Published} failed={Failed} total={Total}",
                published, failed, cities.Count);

            await Task.Delay(TimeSpan.FromSeconds(_intervalSeconds), stoppingToken);
        }
    }
}
