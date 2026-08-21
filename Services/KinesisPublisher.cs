using System.Text;
using System.Text.Json;
using Amazon.Kinesis;
using Amazon.Kinesis.Model;
using WeatherProducer.Models;

namespace WeatherProducer.Services;

/// <summary>
/// Thin wrapper around the Kinesis SDK for publishing sensor readings.
/// Each reading is sent as its own record, JSON-serialized, using the
/// sensor id as the partition key so all readings for a given sensor
/// land on the same shard in order.
/// </summary>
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

    /// <summary>
    /// Serializes <paramref name="reading"/> to JSON and publishes it as a single
    /// Kinesis record. Using <c>reading.SensorId</c> as the partition key guarantees
    /// per-sensor ordering downstream, at the cost of uneven shard distribution if
    /// one sensor publishes far more often than others.
    /// </summary>
    public async Task PublishAsync(SensorReading reading, CancellationToken ct)
    {
        var json  = JsonSerializer.Serialize(reading);
        var bytes = Encoding.UTF8.GetBytes(json);

        using var dataStream = new MemoryStream(bytes);
        var request = new PutRecordRequest
        {
            StreamName   = _streamName,
            PartitionKey = reading.SensorId,
            Data         = dataStream
        };

        var response = await _kinesis.PutRecordAsync(request, ct);

        _logger.LogDebug("published {SensorId} -> shard {Shard} seq {Seq}",
            reading.SensorId, response.ShardId, response.SequenceNumber);
    }
}
