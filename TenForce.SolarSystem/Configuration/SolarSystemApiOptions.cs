using System;
using Microsoft.Extensions.Configuration;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.Exceptions;

namespace TenForce.SolarSystem.Configuration
{
    public class SolarSystemApiOptions
    {
        public const string ApiKeyName = "SOLAR_SYSTEM_API_KEY";
        private const string BaseAddressName = "SolarSystemApi:BaseAddress";
        private const string TimeoutSecondsName = "SolarSystemApi:TimeoutSeconds";

        public string ApiKey { get; set; }
        public Uri BaseAddress { get; set; } = new Uri(UriPath.BaseUri);
        public TimeSpan AttemptTimeout { get; set; } = TimeSpan.FromSeconds(30);
        public int MaxRetries { get; set; } = 2;
        public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(1);

        public static SolarSystemApiOptions FromConfiguration(IConfiguration configuration)
        {
            var options = new SolarSystemApiOptions { ApiKey = configuration[ApiKeyName]?.Trim() };
            if (string.IsNullOrEmpty(options.ApiKey))
            {
                throw new SolarSystemApiException(ExceptionMessage.ApiKeyMissing);
            }

            var baseAddress = configuration[BaseAddressName];
            if (!string.IsNullOrWhiteSpace(baseAddress))
            {
                // The key travels with every request, so plain HTTP is only acceptable on this machine.
                if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out var uri) ||
                    !(uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)))
                {
                    throw new SolarSystemApiException(ExceptionMessage.InvalidBaseAddress);
                }

                options.BaseAddress = uri;
            }

            var timeout = configuration[TimeoutSecondsName];
            if (!string.IsNullOrWhiteSpace(timeout))
            {
                if (!int.TryParse(timeout, out var seconds) || seconds < 1 || seconds > 600)
                {
                    throw new SolarSystemApiException(ExceptionMessage.InvalidTimeout);
                }

                options.AttemptTimeout = TimeSpan.FromSeconds(seconds);
            }

            return options;
        }
    }
}
