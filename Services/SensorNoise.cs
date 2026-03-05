namespace WeatherProducer.Services;

/// <summary>
/// Adds small gaussian noise to real weather readings to simulate
/// actual sensor variance. Values stay realistic but each "device"
/// reads slightly differently from the reference station.
/// </summary>
public static class SensorNoise
{
    private static readonly Random Rng = Random.Shared;

    public static double Temperature(double real)     => real + Gaussian(0, 0.3);
    public static double Humidity(double real)        => Math.Clamp(real + Gaussian(0, 1.5), 0, 100);
    public static double WindSpeed(double real)       => Math.Max(0, real + Gaussian(0, 0.5));
    public static double ApparentTemp(double real)    => real + Gaussian(0, 0.4);

    // Box-Muller transform
    private static double Gaussian(double mean, double stdDev)
    {
        double u1 = 1.0 - Rng.NextDouble();
        double u2 = 1.0 - Rng.NextDouble();
        double z  = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        return mean + stdDev * z;
    }
}
