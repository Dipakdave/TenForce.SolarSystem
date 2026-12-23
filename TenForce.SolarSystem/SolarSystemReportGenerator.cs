using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TenForce.SolarSystem.Configuration;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.Exceptions;
using TenForce.SolarSystem.Domain.Objects;
using TenForce.SolarSystem.Domain.Services.Interfaces;

namespace TenForce.SolarSystem
{
    // Runs the whole report: load the data, process it, show it on screen and write the CSV files.
    internal class SolarSystemReportGenerator
    {
        private const int SuccessExitCode = 0;
        private const int FailureExitCode = 1;

        private readonly IConfiguration _configuration;
        private readonly string _outputFolder;
        private readonly Func<HttpMessageHandler> _primaryHandlerFactory;

        // The primary handler is only supplied by tests, which replace the network with canned responses.
        public SolarSystemReportGenerator(IConfiguration configuration, string outputFolder,
            Func<HttpMessageHandler> primaryHandlerFactory = null)
        {
            _configuration = configuration;
            _outputFolder = outputFolder;
            _primaryHandlerFactory = primaryHandlerFactory;
        }

        public async Task<int> RunAsync(CancellationToken cancellationToken)
        {
            SolarSystemApiOptions options;
            try
            {
                options = SolarSystemApiOptions.FromConfiguration(_configuration);
            }
            catch (SolarSystemApiException exception)
            {
                Console.WriteLine(exception.Message);
                return FailureExitCode;
            }

            var serviceCollection = new ServiceCollection();
            serviceCollection.AddSolarSystemServices(options, _outputFolder, _primaryHandlerFactory);
            await using var serviceProvider = serviceCollection.BuildServiceProvider();
            var logger = serviceProvider.GetRequiredService<ILogger<SolarSystemReportGenerator>>();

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
                    logger.LogError(exception, LogMessage.ApiReadFailed);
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
                logger.LogError(exception, LogMessage.ProcessingFailed);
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
                logger.LogError(exception, LogMessage.ScreenOutputOperationFailed);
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
                logger.LogError(exception, LogMessage.FileOutputOperationFailed);
                Console.WriteLine($"{ExceptionMessage.FileOutputOperationFailed}{exception.Message}");
                return FailureExitCode;
            }

            Console.WriteLine(OutputString.Completed);
            return SuccessExitCode;
        }
    }
}
