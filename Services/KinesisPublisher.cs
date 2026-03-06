using System.Text;
using System.Text.Json;
using Amazon.Kinesis;
using Amazon.Kinesis.Model;
using WeatherProducer.Models;

namespace WeatherProducer.Services;

public class KinesisPublisher
{
    private readonly IAmazonKinesis _kinesis;
    private readonly string _streamName;
    private readonly ILogger<KinesisPublisher> _logger;

    public KinesisPublisher(IAmazonKinesis kinesis, IConfiguration config, ILogger<KinesisPublisher> logger)
    {
        _kinesis    = kinesis;
        _streamName = config["Kinesis:StreamName"] ?? "weather-iot-sensor-readings";
        _logger     = logger;
    }

    public async Task PublishAsync(SensorReading reading, CancellationToken ct)
    {
        var json  = JsonSerializer.Serialize(reading);
        var bytes = Encoding.UTF8.GetBytes(json);

        var request = new PutRecordRequest
        {
            StreamName   = _streamName,
            PartitionKey = reading.SensorId,
            Data         = new MemoryStream(bytes)
        };

        var response = await _kinesis.PutRecordAsync(request, ct);

        _logger.LogDebug("published {SensorId} -> shard {Shard} seq {Seq}",
            reading.SensorId, response.ShardId, response.SequenceNumber);
    }
}
