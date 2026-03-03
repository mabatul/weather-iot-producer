namespace WeatherProducer.Models;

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
