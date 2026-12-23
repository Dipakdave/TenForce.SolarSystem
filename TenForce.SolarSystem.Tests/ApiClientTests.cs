using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TenForce.SolarSystem.Configuration;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.DataTransferObjects;
using TenForce.SolarSystem.Domain.Exceptions;
using TenForce.SolarSystem.Domain.Services;
using TenForce.SolarSystem.Domain.Services.Http;
using Xunit;

namespace TenForce.SolarSystem.Tests
{
    public class ApiClientTests
    {
        private const string OneMoon = @"{""bodies"":[{""id"":""lune"",""avgTemp"":250}]}";

        private static HttpClientService CreateService(FakeHttpMessageHandler fake,
            ListLogger<TransientRetryHandler> retryLog = null, ListLogger<HttpClientService> clientLog = null)
        {
            var options = new SolarSystemApiOptions
            {
                ApiKey = "test-key",
                RetryDelay = TimeSpan.FromMilliseconds(5),
                AttemptTimeout = TimeSpan.FromMilliseconds(500)
            };
            var pipeline = new TransientRetryHandler(options,
                (ILogger<TransientRetryHandler>)retryLog ?? NullLogger<TransientRetryHandler>.Instance)
            {
                InnerHandler = new BearerTokenHandler(options) { InnerHandler = fake }
            };
            return new HttpClientService(new HttpClient(pipeline), options,
                (ILogger<HttpClientService>)clientLog ?? NullLogger<HttpClientService>.Instance);
        }

        private static Task<System.Collections.Generic.IReadOnlyList<MoonDto>> Get(FakeHttpMessageHandler fake) =>
            new MoonService(CreateService(fake)).GetAllMoonsAsync();

        // "aroundPlanet,gt,null" is evaluated by the API as a string comparison and drops
        // every moon of Jupiter, Mars and Neptune.
        [Fact]
        public void MoonQuery_SelectsMoonsByBodyType()
        {
            Assert.EndsWith("filter[]=bodyType,eq,Moon", UriPath.GetAllMoonsQueryParameters);
            Assert.Contains(",gravity,", UriPath.GetAllMoonsQueryParameters, StringComparison.Ordinal);
        }

        // Field names in the data parameter are case sensitive.
        [Fact]
        public void PlanetQuery_RequestsSemimajorAxisAsTheApiSpellsIt()
        {
            Assert.Contains(",semimajorAxis,", UriPath.GetAllPlanetsWithMoonsQueryParameters, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SemimajorAxis_IsReadWithoutLosingPrecision()
        {
            var fake = FakeHttpMessageHandler.Returning(HttpStatusCode.OK,
                @"{""bodies"":[{""id"":""neptune"",""semimajorAxis"":4498396441}]}");

            var planets = await new PlanetService(CreateService(fake)).GetAllPlanetsAsync();

            Assert.Equal(4498396441d, Assert.Single(planets).SemiMajorAxis);
        }

        [Fact]
        public async Task SuccessfulResponse_IsDeserialized()
        {
            var moons = await Get(FakeHttpMessageHandler.Returning(HttpStatusCode.OK, OneMoon));

            Assert.Equal(250, Assert.Single(moons).AvgTemp);
        }

        [Fact]
        public async Task BearerHeader_IsSentByBothServices()
        {
            var fake = FakeHttpMessageHandler.Returning(HttpStatusCode.OK, @"{""bodies"":[]}");
            var service = CreateService(fake);

            await new PlanetService(service).GetAllPlanetsAsync();
            await new MoonService(service).GetAllMoonsAsync();

            Assert.Equal(2, fake.Requests.Count);
            Assert.All(fake.Requests, request => Assert.Equal("Bearer test-key", request.Authorization));
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest, ExceptionMessage.ApiBadRequest)]
        [InlineData(HttpStatusCode.Unauthorized, ExceptionMessage.ApiKeyRejected)]
        [InlineData(HttpStatusCode.Forbidden, ExceptionMessage.ApiKeyRejected)]
        [InlineData(HttpStatusCode.NotFound, ExceptionMessage.ApiNotFound)]
        public async Task PermanentFailure_IsReportedWithoutRetry(HttpStatusCode status, string message)
        {
            var fake = FakeHttpMessageHandler.Returning(status);

            var exception = await Assert.ThrowsAsync<SolarSystemApiException>(() => Get(fake));

            Assert.Equal(message, exception.Message);
            Assert.DoesNotContain("test-key", exception.ToString());
            Assert.Single(fake.Requests);
        }

        [Theory]
        [InlineData(HttpStatusCode.TooManyRequests, ExceptionMessage.ApiRateLimited)]
        [InlineData(HttpStatusCode.InternalServerError, ExceptionMessage.ApiUnavailable)]
        [InlineData(HttpStatusCode.ServiceUnavailable, ExceptionMessage.ApiUnavailable)]
        public async Task TransientFailure_IsRetriedTwiceThenReported(HttpStatusCode status, string message)
        {
            var fake = FakeHttpMessageHandler.Returning(status);

            var exception = await Assert.ThrowsAsync<SolarSystemApiException>(() => Get(fake));

            Assert.Equal(message, exception.Message);
            Assert.Equal(3, fake.Requests.Count);
        }

        [Fact]
        public async Task TransientFailure_ThenSuccess_Recovers()
        {
            var fake = new FakeHttpMessageHandler((_, attempt, _) => Task.FromResult(attempt == 1
                ? FakeHttpMessageHandler.Json("", HttpStatusCode.BadGateway)
                : FakeHttpMessageHandler.Json(OneMoon)));

            Assert.Single(await Get(fake));
            Assert.Equal(2, fake.Requests.Count);
        }


        [Fact]
        public async Task TransientFailure_IsLoggedAsWarning_WithoutTheKey()
        {
            var retryLog = new ListLogger<TransientRetryHandler>();
            var fake = new FakeHttpMessageHandler((_, attempt, _) => Task.FromResult(attempt == 1
                ? FakeHttpMessageHandler.Json("", HttpStatusCode.BadGateway)
                : FakeHttpMessageHandler.Json(OneMoon)));

            await new MoonService(CreateService(fake, retryLog)).GetAllMoonsAsync();

            var entry = Assert.Single(retryLog.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Contains("502", entry.Message);
            Assert.DoesNotContain("test-key", entry.Message);
        }

        [Fact]
        public async Task RejectedKey_IsLoggedOnceAsWarning_WithoutTheKey()
        {
            var clientLog = new ListLogger<HttpClientService>();
            var fake = FakeHttpMessageHandler.Returning(HttpStatusCode.Forbidden);

            await Assert.ThrowsAsync<SolarSystemApiException>(
                () => new MoonService(CreateService(fake, clientLog: clientLog)).GetAllMoonsAsync());

            var entry = Assert.Single(clientLog.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Contains("403", entry.Message);
            Assert.DoesNotContain("test-key", entry.Message);
        }
        [Fact]
        public async Task NetworkFailure_IsReportedAsUnreachable()
        {
            var fake = new FakeHttpMessageHandler((_, _, _) => throw new HttpRequestException("offline"));

            var exception = await Assert.ThrowsAsync<SolarSystemApiException>(() => Get(fake));

            Assert.Equal(ExceptionMessage.ApiUnreachable, exception.Message);
            Assert.Equal(3, fake.Requests.Count);
        }

        [Fact]
        public async Task Timeout_IsReported()
        {
            var fake = new FakeHttpMessageHandler(async (_, _, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);
                return null;
            });

            var exception = await Assert.ThrowsAsync<SolarSystemApiException>(() => Get(fake));

            Assert.Equal(ExceptionMessage.ApiTimeout, exception.Message);
        }

        [Fact]
        public async Task CallerCancellation_IsNotReportedAsTimeout()
        {
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            var service = new MoonService(CreateService(FakeHttpMessageHandler.Returning(HttpStatusCode.OK, OneMoon)));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetAllMoonsAsync(cancellation.Token));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("<html>gateway</html>")]
        [InlineData("{}")]
        [InlineData(@"{""bodies"":null}")]
        [InlineData(@"{""bodies"":[null]}")]
        [InlineData(@"{""bodies"":[{""id"":""x"",""avgTemp"":""warm""}]}")]
        public async Task UnexpectedBody_IsReported(string body)
        {
            var fake = FakeHttpMessageHandler.Returning(HttpStatusCode.OK, body);

            var exception = await Assert.ThrowsAsync<SolarSystemApiException>(() => Get(fake));

            Assert.Equal(ExceptionMessage.UnexpectedApiResponse, exception.Message);
        }
    }
}
