using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using log4net;
using log4net.Config;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TenForce.SolarSystem.Configuration;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.Exceptions;
using TenForce.SolarSystem.Domain.Objects;
using TenForce.SolarSystem.Domain.Services;
using TenForce.SolarSystem.Domain.Services.Http;
using TenForce.SolarSystem.Domain.Services.Interfaces;
using TenForce.SolarSystem.Utilities;

namespace TenForce.SolarSystem
{
    class Program
    {
        private const int SuccessExitCode = 0;
        private const int FailureExitCode = 1;

        static async Task<int> Main(string[] args)
        {
            // Resolved next to the executable, so logging does not depend on the directory the app is started from.
            XmlConfigurator.Configure(LogManager.GetRepository(Assembly.GetEntryAssembly()),
                new FileInfo(Path.Combine(AppContext.BaseDirectory, ConfigurationFileName.Logger)));

            // Sources added later win, so the environment variable overrides a user secret.
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<Program>(optional: true)
                .AddEnvironmentVariables()
                .Build();

            using var cancellation = new CancellationTokenSource();
            Console.CancelKeyPress += (sender, eventArgs) =>
            {
                eventArgs.Cancel = true;
                cancellation.Cancel();
            };

            return await RunAsync(configuration, PathName.PathToOutputFolder, cancellation.Token);
        }

        // The primary handler is only supplied by tests, which replace the network with canned responses.
        internal static async Task<int> RunAsync(IConfiguration configuration, string outputFolder,
            CancellationToken cancellationToken, Func<HttpMessageHandler> primaryHandlerFactory = null)
        {
            SolarSystemApiOptions options;
            try
            {
                options = SolarSystemApiOptions.FromConfiguration(configuration);
            }
            catch (SolarSystemApiException exception)
            {
                Console.WriteLine(exception.Message);
                return FailureExitCode;
            }

            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection, options, outputFolder, primaryHandlerFactory);
            await using var serviceProvider = serviceCollection.BuildServiceProvider();

            SolarSystemData data;
            try
            {
                Console.WriteLine(OutputString.LoadingData);
                // The two requests don't depend on each other, so there is no reason to wait for one before starting the other.
                var planetsTask = serviceProvider.GetRequiredService<IPlanetService>().GetAllPlanetsAsync(cancellationToken);
                var moonsTask = serviceProvider.GetRequiredService<IMoonService>().GetAllMoonsAsync(cancellationToken);
                await Task.WhenAll(planetsTask, moonsTask);

                Console.WriteLine(OutputString.ProcessingData);
                data = serviceProvider.GetRequiredService<ISolarSystemDataProcessor>().Process(await planetsTask, await moonsTask);
            }
            catch (SolarSystemApiException exception)
            {
                // Logs share the console with the user, so a stack trace is only worth printing when
                // there is an underlying failure to diagnose. A rejected key has none.
                if (exception.InnerException != null)
                {
                    Logger.Instance.Error(exception.Message, exception);
                }

                Console.WriteLine(exception.Message);
                return FailureExitCode;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                Console.WriteLine(ExceptionMessage.Cancelled);
                return FailureExitCode;
            }
            catch (Exception exception)
            {
                Logger.Instance.Error(ExceptionMessage.ProcessingFailed, exception);
                Console.WriteLine($"{ExceptionMessage.ProcessingFailed}{exception.Message}");
                return FailureExitCode;
            }

            Console.WriteLine(OutputString.WritingData);
            try
            {
                var screenOutputService = serviceProvider.GetRequiredService<IOutputService>();
                screenOutputService.OutputAllPlanetsAndTheirAverageMoonGravityToConsole(data.Planets);
                screenOutputService.OutputAllMoonsAndTheirMassToConsole(data.Moons);
                screenOutputService.OutputAllPlanetsAndTheirMoonsToConsole(data.Planets);
                screenOutputService.OutputAllPlanetsAndTheirAverageMoonTemperatureToConsole(data.Planets);
            }
            catch (Exception exception)
            {
                Logger.Instance.Error(LoggerMessage.ScreenOutputOperationFailed, exception);
                Console.WriteLine($"{ExceptionMessage.ScreenOutputOperationFailed}{exception.Message}");
                return FailureExitCode;
            }

            try
            {
                await serviceProvider.GetRequiredService<IFileOutputService>().WriteAllAsync(data, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                Console.WriteLine(ExceptionMessage.Cancelled);
                return FailureExitCode;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Logger.Instance.Error(LoggerMessage.FileOutputOperationFailed, exception);
                Console.WriteLine($"{ExceptionMessage.FileOutputOperationFailed}{exception.Message}");
                return FailureExitCode;
            }

            Console.WriteLine(OutputString.Completed);
            return SuccessExitCode;
        }

        private static void ConfigureServices(IServiceCollection serviceCollection, SolarSystemApiOptions options,
            string outputFolder, Func<HttpMessageHandler> primaryHandlerFactory)
        {
            serviceCollection.AddSingleton(options);
            serviceCollection.AddTransient<BearerTokenHandler>();
            serviceCollection.AddTransient<TransientRetryHandler>();

            var httpClientBuilder = serviceCollection.AddHttpClient<HttpClientService>()
                .AddHttpMessageHandler<TransientRetryHandler>()
                .AddHttpMessageHandler<BearerTokenHandler>();
            if (primaryHandlerFactory != null)
            {
                httpClientBuilder.ConfigurePrimaryHttpMessageHandler(primaryHandlerFactory);
            }

            serviceCollection.AddSingleton<IPlanetService, PlanetService>();
            serviceCollection.AddSingleton<IMoonService, MoonService>();
            serviceCollection.AddSingleton<ISolarSystemDataProcessor, SolarSystemDataProcessor>();
            serviceCollection.AddSingleton<IOutputService, ScreenOutputService>();
            serviceCollection.AddSingleton<IFileOutputService>(_ => new FileOutputService(outputFolder));
        }
    }
}
