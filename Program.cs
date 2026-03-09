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
                ServiceURL              = endpoint,
                AuthenticationRegion    = region,
                ForcePathStyle          = true
            };
            return new AmazonKinesisClient(new BasicAWSCredentials("test", "test"), config);
        });

        services.AddHttpClient<OpenMeteoClient>();
        services.AddSingleton<KinesisPublisher>();
        services.AddHostedService<Worker>();
    })
    .Build();

await host.RunAsync();
