# weather-iot-producer

A .NET 8 Worker Service that polls real weather data from [Open-Meteo](https://open-meteo.com/)
and publishes simulated IoT sensor readings to an Amazon Kinesis Data Stream.

No API key required. Open-Meteo is completely free and open-source.

## How it works

```
Open-Meteo API  ──►  Gaussian noise  ──►  SensorReading  ──►  Kinesis stream
(real weather)        (± 0.3 °C)          (JSON record)        (one per city)
```

Every `IntervalSeconds` (default 30s) the worker loops through all configured
cities, fetches current weather conditions, adds a small random variance to
simulate real sensor hardware behaviour, and publishes each reading as a
JSON record to Kinesis using `sensor_id` as the partition key.

## Simulated sensors

| Sensor ID    | City      | Latitude  | Longitude  |
|--------------|-----------|-----------|------------|
| sensor-mia   | Miami     |  25.7617  |  -80.1918  |
| sensor-ber   | Berlin    |  52.5200  |   13.4050  |
| sensor-tyo   | Tokyo     |  35.6762  |  139.6503  |
| sensor-syd   | Sydney    | -33.8688  |  151.2093  |
| sensor-bog   | Bogota    |   4.7110  |  -74.0721  |
| sensor-cai   | Cairo     |  30.0444  |   31.2357  |
| sensor-bom   | Mumbai    |  19.0760  |   72.8777  |
| sensor-yyz   | Toronto   |  43.6532  |  -79.3832  |
| sensor-lhr   | London    |  51.5074  |   -0.1278  |
| sensor-sin   | Singapore |   1.3521  |  103.8198  |

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Docker (optional, for containerised runs)
- A running [Floci](https://github.com/floci-io/floci) instance or real AWS Kinesis stream

## Configuration

Settings live in `appsettings.json` and can be overridden with environment variables.
ASP.NET Core uses `__` as the section separator for env vars.

| Key | Default | Env var override |
|-----|---------|-----------------|
| `Kinesis:StreamName` | `weather-iot-sensor-readings` | `Kinesis__StreamName` |
| `Kinesis:EndpointUrl` | `http://localhost:4566` | `Kinesis__EndpointUrl` |
| `Producer:IntervalSeconds` | `30` | `Producer__IntervalSeconds` |
| `AWS:Region` | `us-east-1` | `AWS__Region` |

> When running inside Docker Compose, set `Kinesis__EndpointUrl=http://floci:4566`
> so the container resolves Floci by service name.

## Running locally

```bash
dotnet restore
dotnet run
```

The worker connects to Floci at `http://localhost:4566` by default.
Make sure Floci is running first (`docker compose up -d floci` from `weather-iot-infra`).

## Running with Docker

```bash
# build
docker build -t weather-producer:latest .

# run
docker run --rm \
  -e Kinesis__EndpointUrl=http://host.docker.internal:4566 \
  -e AWS_ACCESS_KEY_ID=test \
  -e AWS_SECRET_ACCESS_KEY=test \
  weather-producer:latest
```

> In the full Docker Compose stack the service starts automatically.
> See `weather-iot-infra/docker-compose.yml`.

## Sensor reading payload

Each Kinesis record contains a JSON-serialised `SensorReading`:

```json
{
  "sensorId":            "sensor-mia",
  "city":                "Miami",
  "latitude":            25.7617,
  "longitude":           -80.1918,
  "temperature":         28.4,
  "apparentTemperature": 31.1,
  "humidity":            72.0,
  "windSpeed":           3.8,
  "timestamp":           "2026-06-25T14:00:00.000Z"
}
```

## Jenkins pipeline

The `Jenkinsfile` at the repo root defines a four-stage pipeline:

| Stage | Command | Notes |
|-------|---------|-------|
| Restore | `dotnet restore` | downloads NuGet packages |
| Build | `dotnet build -c Release` | compile check |
| Docker Build & Push | `docker build` → `docker push localhost:5000/weather-producer:latest` | pushes to local registry |
| Redeploy | `docker compose restart producer` | picks up the new image |

Trigger it manually from the Jenkins UI after any code change.

## Project structure

```
WeatherProducer.csproj
Program.cs           dependency injection + Kinesis client setup
Worker.cs            main loop: fetch → noise → publish
Models/
  SensorReading.cs   record type
Services/
  OpenMeteoClient.cs HTTP client with exponential-backoff retry
  KinesisPublisher.cs  PutRecord wrapper
  SensorNoise.cs      Box-Muller Gaussian noise
appsettings.json
Dockerfile
```
