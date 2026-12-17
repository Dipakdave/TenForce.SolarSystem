using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TenForce.SolarSystem.Configuration;
using TenForce.SolarSystem.Utilities;

namespace TenForce.SolarSystem.Domain.Services.Http
{
    public class TransientRetryHandler : DelegatingHandler
    {
        private readonly SolarSystemApiOptions _options;

        public TransientRetryHandler(SolarSystemApiOptions options)
        {
            _options = options;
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

                    Logger.Instance.Warn($"Transient response {(int)response.StatusCode}, retrying.");
                    response.Dispose();
                }
                catch (HttpRequestException exception) when (!isLastAttempt)
                {
                    Logger.Instance.Warn("Network failure, retrying.", exception);
                }
                // A cancellation the caller did not ask for is the attempt timeout expiring.
                catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
                {
                    if (isLastAttempt)
                    {
                        throw new TimeoutException("The request timed out.", exception);
                    }

                    Logger.Instance.Warn("Request timed out, retrying.");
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
