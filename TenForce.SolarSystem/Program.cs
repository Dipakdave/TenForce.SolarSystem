using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using TenForce.SolarSystem.Constants;

namespace TenForce.SolarSystem
{
    class Program
    {
        static async Task<int> Main(string[] args)
        {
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

            var reportGenerator = new SolarSystemReportGenerator(configuration, PathName.PathToOutputFolder);
            return await reportGenerator.RunAsync(cancellation.Token);
        }
    }
}
