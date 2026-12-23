using System;
using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TenForce.SolarSystem.Domain.Services;
using TenForce.SolarSystem.Domain.Services.Http;
using TenForce.SolarSystem.Domain.Services.Interfaces;

namespace TenForce.SolarSystem.Configuration
{
    internal static class ServiceCollectionExtensions
    {
        // The primary handler is only supplied by tests, which replace the network with canned responses.
        public static IServiceCollection AddSolarSystemServices(this IServiceCollection services,
            SolarSystemApiOptions options, string outputFolder, Func<HttpMessageHandler> primaryHandlerFactory = null)
        {
            services.AddSingleton(options);
            services.AddTransient<BearerTokenHandler>();
            services.AddTransient<TransientRetryHandler>();
            services.AddLogging(builder =>
            {
                // The HTTP client logs every request at Information level, which only adds noise to the console.
                builder.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
                builder.AddSimpleConsole(console =>
                {
                    console.SingleLine = true;
                    console.TimestampFormat = "HH:mm:ss ";
                });
            });

            var httpClientBuilder = services.AddHttpClient<HttpClientService>()
                .AddHttpMessageHandler<TransientRetryHandler>()
                .AddHttpMessageHandler<BearerTokenHandler>();
            if (primaryHandlerFactory != null)
            {
                httpClientBuilder.ConfigurePrimaryHttpMessageHandler(primaryHandlerFactory);
            }

            services.AddSingleton<IPlanetService, PlanetService>();
            services.AddSingleton<IMoonService, MoonService>();
            services.AddSingleton<ISolarSystemDataProcessor, SolarSystemDataProcessor>();
            services.AddSingleton<IOutputService, ScreenOutputService>();
            services.AddSingleton<IFileOutputService>(_ => new FileOutputService(outputFolder));

            return services;
        }
    }
}
