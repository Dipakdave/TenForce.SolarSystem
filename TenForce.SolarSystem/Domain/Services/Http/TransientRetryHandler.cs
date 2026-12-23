using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using TenForce.SolarSystem.Configuration;

namespace TenForce.SolarSystem.Domain.Services.Http
{
    public class TransientRetryHandler : DelegatingHandler
    {
        private readonly SolarSystemApiOptions _options;
        private readonly ILogger<TransientRetryHandler> _logger;

        public TransientRetryHandler(SolarSystemApiOptions options, ILogger<TransientRetryHandler> logger)
        {
            _options = options;
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            for (var attempt = 0; ; attempt++)
            {
                var isLastAttempt = attempt >= _options.MaxRetries;

                using var attemptTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                attemptTimeout.CancelAfter(_options.AttemptTimeout);

                try
                {
                    var response = await base.SendAsync(request, attemptTimeout.Token);
                    if (isLastAttempt || !IsTransient(response.StatusCode))
                    {
                        return response;
                    }

                    _logger.LogWarning("Transient response {StatusCode}, retrying.", (int)response.StatusCode);
                    response.Dispose();
                }
                catch (HttpRequestException exception) when (!isLastAttempt)
                {
                    _logger.LogWarning(exception, "Network failure, retrying.");
                }
                // A cancellation the caller did not ask for is the attempt timeout expiring.
                catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
                {
                    if (isLastAttempt)
                    {
                        throw new TimeoutException("The request timed out.", exception);
                    }

                    _logger.LogWarning("Request timed out, retrying.");
                }

                await Task.Delay(_options.RetryDelay * (attempt + 1), cancellationToken);
            }
        }

        // Other 4xx responses will fail the same way every time, so repeating them only adds load.
        private static bool IsTransient(HttpStatusCode statusCode)
        {
            return statusCode == HttpStatusCode.RequestTimeout
                   || statusCode == HttpStatusCode.TooManyRequests
                   || (int)statusCode >= 500;
        }
    }
}
