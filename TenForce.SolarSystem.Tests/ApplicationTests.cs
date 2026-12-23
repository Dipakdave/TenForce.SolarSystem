using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using TenForce.SolarSystem.Configuration;
using TenForce.SolarSystem.Constants;
using Xunit;

namespace TenForce.SolarSystem.Tests
{
    public class ApplicationTests
    {
        private const string Key = "secret-test-key";

        private const string Planets = @"{""bodies"":[
            {""id"":""venus"",""moons"":null},
            {""id"":""mars"",""moons"":[
                {""moon"":""Phobos"",""rel"":""https://example.test/rest/bodies/phobos""},
                {""moon"":""Deimos"",""rel"":""https://example.test/rest/bodies/deimos""}]}]}";

        private const string Moons = @"{""bodies"":[
            {""id"":""phobos"",""avgTemp"":233,""gravity"":0.0057,""aroundPlanet"":{""planet"":""mars""}},
            {""id"":""deimos"",""avgTemp"":234,""gravity"":0.0031,""aroundPlanet"":{""planet"":""mars""}}]}";

        private static IConfiguration Configuration(string key, params (string Name, string Value)[] extra)
        {
            var values = new Dictionary<string, string> { [SolarSystemApiOptions.ApiKeyName] = key };
            foreach (var (name, value) in extra) values[name] = value;
            return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        }

        private static FakeHttpMessageHandler Api() => new((request, _, _) => Task.FromResult(
            FakeHttpMessageHandler.Json(request.RequestUri.Query.Contains("isPlanet") ? Planets : Moons)));

        [Fact]
        public async Task FullRun_PrintsProgress_WritesFiles_AndMakesTwoAuthenticatedRequests()
        {
            using var folder = new TempFolder();
            using var console = new ConsoleCapture();
            var api = Api();

            var exitCode = await new SolarSystemReportGenerator(Configuration(Key), folder.Path, () => api)
                .RunAsync(CancellationToken.None);

            Assert.Equal(0, exitCode);
            Assert.Equal(2, api.Requests.Count);
            Assert.All(api.Requests, r => Assert.Equal($"Bearer {Key}", r.Authorization));

            var text = console.Text;
            var loading = text.IndexOf(OutputString.LoadingData, StringComparison.Ordinal);
            var processing = text.IndexOf(OutputString.ProcessingData, StringComparison.Ordinal);
            var writing = text.IndexOf(OutputString.WritingData, StringComparison.Ordinal);
            var completed = text.IndexOf(OutputString.Completed, StringComparison.Ordinal);
            Assert.True(loading >= 0 && loading < processing && processing < writing && writing < completed);
            Assert.DoesNotContain(Key, text);

            foreach (var file in Directory.GetFiles(folder.Path))
            {
                Assert.DoesNotContain(Key, File.ReadAllText(file));
            }

            Assert.Contains("Mars,2,2,233.50",
                File.ReadAllLines(Path.Combine(folder.Path, PathName.AllPlanetsAndTheirAverageMoonTemperatureFile)));

            Assert.Contains("Mars,2,2,0.0044",
                File.ReadAllLines(Path.Combine(folder.Path, PathName.AllPlanetsAndTheirAverageMoonGravityFile)));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task MissingKey_FailsBeforeAnyRequest(string key)
        {
            using var folder = new TempFolder();
            using var console = new ConsoleCapture();
            var api = Api();

            var exitCode = await new SolarSystemReportGenerator(Configuration(key), folder.Path, () => api)
                .RunAsync(CancellationToken.None);

            Assert.Equal(1, exitCode);
            Assert.Empty(api.Requests);
            Assert.Contains(ExceptionMessage.ApiKeyMissing, console.Text);
        }

        [Fact]
        public async Task RejectedKey_FailsWithoutWritingFilesOrLeakingTheKey()
        {
            using var folder = new TempFolder();
            using var console = new ConsoleCapture();
            var api = FakeHttpMessageHandler.Returning(HttpStatusCode.Unauthorized);

            var exitCode = await new SolarSystemReportGenerator(Configuration(Key), folder.Path, () => api)
                .RunAsync(CancellationToken.None);

            Assert.Equal(1, exitCode);
            Assert.Contains(ExceptionMessage.ApiKeyRejected, console.Text);
            Assert.DoesNotContain(Key, console.Text);
            Assert.DoesNotContain(OutputString.Completed, console.Text);
            Assert.False(Directory.Exists(folder.Path));
        }

        [Fact]
        public async Task UnwritableOutput_IsReported()
        {
            using var folder = new TempFolder();
            using var console = new ConsoleCapture();
            Directory.CreateDirectory(Path.Combine(folder.Path, PathName.AllPlanetsAndTheirMoonsFile));

            var exitCode = await new SolarSystemReportGenerator(Configuration(Key), folder.Path, Api)
                .RunAsync(CancellationToken.None);

            Assert.Equal(1, exitCode);
            Assert.Contains(ExceptionMessage.FileOutputOperationFailed, console.Text);
        }

        [Theory]
        [InlineData("SolarSystemApi:BaseAddress", "http://example.com", ExceptionMessage.InvalidBaseAddress)]
        [InlineData("SolarSystemApi:BaseAddress", "not a url", ExceptionMessage.InvalidBaseAddress)]
        [InlineData("SolarSystemApi:TimeoutSeconds", "0", ExceptionMessage.InvalidTimeout)]
        [InlineData("SolarSystemApi:TimeoutSeconds", "soon", ExceptionMessage.InvalidTimeout)]
        public async Task InvalidConfiguration_IsReported(string name, string value, string message)
        {
            using var folder = new TempFolder();
            using var console = new ConsoleCapture();

            var exitCode = await new SolarSystemReportGenerator(Configuration(Key, (name, value)), folder.Path, Api)
                .RunAsync(CancellationToken.None);

            Assert.Equal(1, exitCode);
            Assert.Contains(message, console.Text);
        }
    }
}
