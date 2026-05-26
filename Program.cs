using Amazon;
using Amazon.Kinesis;
using Amazon.Runtime;
using WeatherProducer;
using WeatherProducer.Services;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((ctx, services) =>
    {
        var endpoint = ctx.Configuration["Kinesis:EndpointUrl"] ?? "http://localhost:4566";
        var region   = ctx.Configuration["AWS:Region"] ?? "us-east-1";

        services.AddSingleton<IAmazonKinesis>(_ =>
        {
            var config = new AmazonKinesisConfig
            {
                ServiceURL           = endpoint,
                AuthenticationRegion = region,
                ForcePathStyle       = true
            };
            // BasicAWSCredentials with dummy values - floci doesnt validate them
            var creds = new BasicAWSCredentials(
                ctx.Configuration["AWS_ACCESS_KEY_ID"]     ?? "test",
                ctx.Configuration["AWS_SECRET_ACCESS_KEY"] ?? "test"
            );
            return new AmazonKinesisClient(creds, config);
        });

        services.AddHttpClient<OpenMeteoClient>();
        services.AddSingleton<KinesisPublisher>();
        services.AddHostedService<Worker>();
    })
    .Build();

await host.RunAsync();
