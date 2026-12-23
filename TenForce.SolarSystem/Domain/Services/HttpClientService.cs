using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using TenForce.SolarSystem.Configuration;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.DataTransferObjects.JsonObjects;
using TenForce.SolarSystem.Domain.Exceptions;

namespace TenForce.SolarSystem.Domain.Services
{
    ///<summary>
    /// A service to create the HttpClient and to read bodies from the API. 
    ///</summary>
    public class HttpClientService
    {
        private readonly ILogger<HttpClientService> _logger;

        public HttpClient Client { get; }

        public HttpClientService(HttpClient client, SolarSystemApiOptions options, ILogger<HttpClientService> logger)
        {
            Client = client;
            _logger = logger;
            Client.BaseAddress = options.BaseAddress;
            Client.DefaultRequestHeaders.Accept.Add(new
                MediaTypeWithQualityHeaderValue(HttpClientSettings.JsonType));

            // Each attempt has its own timeout in TransientRetryHandler; this one has to leave room for all of them.
            var attempts = options.MaxRetries + 1;
            Client.Timeout = options.AttemptTimeout * attempts + options.RetryDelay * (attempts * attempts);
        }

        // Failures are thrown instead of being turned into an empty list, because an empty list
        // would tell the user "no planets found" when the real problem is, say, a rejected key.
        public async Task<IReadOnlyList<T>> GetBodiesAsync<T>(string requestUri, CancellationToken cancellationToken)
        {
            string content;
            try
            {
                using var response = await Client.GetAsync(requestUri, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(LogMessage.GetRequestFailed, (int)response.StatusCode);
                    throw new SolarSystemApiException(DescribeFailure(response.StatusCode));
                }

                content = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                throw new SolarSystemApiException(ExceptionMessage.ApiUnreachable, exception);
            }
            catch (TimeoutException exception)
            {
                throw new SolarSystemApiException(ExceptionMessage.ApiTimeout, exception);
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                throw new SolarSystemApiException(ExceptionMessage.ApiTimeout, exception);
            }

            JsonResult<T> results;
            try
            {
                results = JsonConvert.DeserializeObject<JsonResult<T>>(content);
            }
            catch (Exception exception) when (exception is JsonException || exception is FormatException ||
                                              exception is ArgumentException || exception is OverflowException)
            {
                throw new SolarSystemApiException(ExceptionMessage.UnexpectedApiResponse, exception);
            }

            if (results?.Bodies == null || results.Bodies.Any(body => body == null))
            {
                throw new SolarSystemApiException(ExceptionMessage.UnexpectedApiResponse);
            }

            return results.Bodies;
        }

        private static string DescribeFailure(HttpStatusCode statusCode)
        {
            switch (statusCode)
            {
                case HttpStatusCode.BadRequest:
                    return ExceptionMessage.ApiBadRequest;
                case HttpStatusCode.Unauthorized:
                case HttpStatusCode.Forbidden:
                    return ExceptionMessage.ApiKeyRejected;
                case HttpStatusCode.NotFound:
                    return ExceptionMessage.ApiNotFound;
                case HttpStatusCode.TooManyRequests:
                    return ExceptionMessage.ApiRateLimited;
                default:
                    return (int)statusCode >= 500
                        ? ExceptionMessage.ApiUnavailable
                        : $"{ExceptionMessage.ApiUnexpectedStatus}{(int)statusCode}.";
            }
        }
    }
}
