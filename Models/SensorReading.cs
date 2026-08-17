namespace WeatherProducer.Models;

/// <summary>
/// Shape of a simulated sensor reading published to Kinesis. Mirrors the model
/// consumed downstream by the Lambda stream processor.
/// </summary>
/// <param name="SensorId">Unique identifier of the sensor (e.g. "sensor-mia").</param>
/// <param name="City">Human-readable city/location name.</param>
/// <param name="Latitude">Sensor location latitude, in decimal degrees.</param>
/// <param name="Longitude">Sensor location longitude, in decimal degrees.</param>
/// <param name="Temperature">Air temperature in degrees Celsius, with simulated noise applied.</param>
/// <param name="ApparentTemperature">"Feels like" temperature in degrees Celsius, with simulated noise applied.</param>
/// <param name="Humidity">Relative humidity as a percentage (0-100), with simulated noise applied.</param>
/// <param name="WindSpeed">Wind speed in meters per second, with simulated noise applied.</param>
/// <param name="Timestamp">ISO 8601 UTC timestamp set at publish time (not the API's own timestamp).</param>
public record SensorReading(
    string SensorId,
    string City,
    double Latitude,
    double Longitude,
    double Temperature,
    double ApparentTemperature,
    double Humidity,
    double WindSpeed,
    string Timestamp
);
