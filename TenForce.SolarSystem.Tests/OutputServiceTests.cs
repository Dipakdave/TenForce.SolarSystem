using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.DataTransferObjects;
using TenForce.SolarSystem.Domain.Objects;
using TenForce.SolarSystem.Domain.Services;
using Xunit;

namespace TenForce.SolarSystem.Tests
{
    public class OutputServiceTests
    {
        private static SolarSystemData SampleData() => new SolarSystemDataProcessor().Process(
            new[]
            {
                new PlanetDto { Id = "venus" },
                new PlanetDto { Id = "terre" },
                new PlanetDto { Id = "mars" }
            },
            new[]
            {
                new MoonDto { Id = "lune", AroundPlanet = "terre", AvgTemp = 250.25, Gravity = 1.62, MassValue = 7.346f, MassExponent = 22 },
                new MoonDto { Id = "phobos", AroundPlanet = "mars" }
            });

        [Fact]
        public void TemperatureList_ShowsOnlyPlanetsWithMoons()
        {
            using var console = new ConsoleCapture();

            new ScreenOutputService().OutputAllPlanetsAndTheirAverageMoonTemperatureToConsole(SampleData().Planets);

            Assert.Contains("250.25", console.Text);
            Assert.Contains("Terre", console.Text);
            Assert.Contains("Mars", console.Text);
            Assert.Contains("N/A", console.Text);
            Assert.DoesNotContain("Venus", console.Text);
        }

        [Fact]
        public void TemperatureList_WithoutAnyMoons_SaysSo()
        {
            using var console = new ConsoleCapture();
            var planets = new[] { new Planet(new PlanetDto { Id = "venus" }) };

            new ScreenOutputService().OutputAllPlanetsAndTheirAverageMoonTemperatureToConsole(planets);

            Assert.Contains(OutputString.NoPlanetsWithMoonsFound, console.Text);
        }


        [Fact]
        public void GravityList_ShowsAverageWhereKnownAndNotAvailableElsewhere()
        {
            using var console = new ConsoleCapture();

            new ScreenOutputService().OutputAllPlanetsAndTheirAverageMoonGravityToConsole(SampleData().Planets);

            Assert.Contains("1.6200", console.Text);
            Assert.Contains("Terre", console.Text);
            Assert.Contains("N/A", console.Text);
            Assert.Contains("Venus", console.Text);
        }
        [Fact]
        public void ExistingMassList_StillShowsMoonAndExponent()
        {
            using var console = new ConsoleCapture();

            new ScreenOutputService().OutputAllMoonsAndTheirMassToConsole(SampleData().Moons);

            Assert.Contains(OutputString.MoonMassExponent, console.Text);
            Assert.Contains("Lune", console.Text);
            Assert.Contains("22", console.Text);
        }

        [Fact]
        public void ExistingPlanetList_StillShowsAllPlanetsAndTheirMoons()
        {
            using var console = new ConsoleCapture();

            new ScreenOutputService().OutputAllPlanetsAndTheirMoonsToConsole(SampleData().Planets);

            Assert.Contains("Venus", console.Text);
            Assert.Contains("Phobos", console.Text);
        }

        [Fact]
        public async Task CsvFiles_ContainTheSameDataIndependentOfCulture()
        {
            using var folder = new TempFolder();
            using var console = new ConsoleCapture();
            var originalCulture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("nl-BE");
            try
            {
                await new FileOutputService(folder.Path).WriteAllAsync(SampleData(), CancellationToken.None);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }

            var temperatures = File.ReadAllLines(Path.Combine(folder.Path, PathName.AllPlanetsAndTheirAverageMoonTemperatureFile));
            Assert.Equal(new[]
            {
                "Planet's Id,Total Moons,Moons With Data,Average Moon Temperature (K)",
                "Terre,1,1,250.25",
                "Mars,1,0,N/A"
            }, temperatures);

            var masses = File.ReadAllLines(Path.Combine(folder.Path, PathName.AllMoonsAndTheirMassFile));
            Assert.Contains("Lune,22,7.346", masses);

            var gravity = File.ReadAllLines(Path.Combine(folder.Path, PathName.AllPlanetsAndTheirAverageMoonGravityFile));
            Assert.Equal(new[]
            {
                "Planet's Id,Total Moons,Moons With Data,The Planet's Average Moon Gravity (m/s2)",
                "Terre,1,1,1.6200",
                "Mars,1,0,N/A"
            }, gravity);

            var moons = File.ReadAllLines(Path.Combine(folder.Path, PathName.AllPlanetsAndTheirMoonsFile));
            Assert.Contains("Venus,0,0,", moons);
            Assert.Contains("Mars,0,1,Phobos", moons);
        }
    }
}
