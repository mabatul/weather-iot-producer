namespace WeatherProducer;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // TODO: wire up OpenMeteo client and Kinesis publisher
        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("worker tick at: {time}", DateTimeOffset.Now);
            await Task.Delay(30_000, stoppingToken);
        }
    }
}
