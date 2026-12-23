using System.Linq;
using Newtonsoft.Json;
using TenForce.SolarSystem.Domain.DataTransferObjects;
using TenForce.SolarSystem.Domain.DataTransferObjects.JsonObjects;
using TenForce.SolarSystem.Domain.Objects;
using TenForce.SolarSystem.Domain.Services;
using Xunit;

namespace TenForce.SolarSystem.Tests
{
    public class SolarSystemDataProcessorTests
    {
        private static PlanetDto PlanetWith(string id, params string[] moonIds) => new()
        {
            Id = id,
            Moons = moonIds.Select(m => new MoonDto { Rel = $"https://example.test/rest/bodies/{m}" }).ToArray()
        };

        private static MoonDto MoonOf(string parent, string id, double? temperature, double? gravity = null) =>
            new() { Id = id, AroundPlanet = parent, AvgTemp = temperature, Gravity = gravity };

        private static Planet ProcessSingle(PlanetDto planet, params MoonDto[] moons) =>
            new SolarSystemDataProcessor().Process(new[] { planet }, moons).Planets.Single();

        [Fact]
        public void MultipleMoons_AreAveraged()
        {
            var planet = ProcessSingle(PlanetWith("p", "a", "b", "c"),
                MoonOf("p", "a", 100), MoonOf("p", "b", 200), MoonOf("p", "c", 201));

            Assert.Equal(167, planet.AverageMoonTemperature.Value, 6);
            Assert.Equal(3, planet.MoonsWithTemperatureCount);
        }

        [Fact]
        public void OneMoon_AverageIsItsTemperature()
        {
            var planet = ProcessSingle(PlanetWith("terre", "lune"), MoonOf("terre", "lune", 250));

            Assert.Equal(250, planet.AverageMoonTemperature);
        }

        [Fact]
        public void NoMoons_PlanetHasNoMoonsAndNoAverage()
        {
            var planet = ProcessSingle(new PlanetDto { Id = "venus" });

            Assert.False(planet.HasMoons());
            Assert.Null(planet.AverageMoonTemperature);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0d)]
        [InlineData(-5d)]
        public void UnknownTemperature_IsExcludedFromSumAndCount(double? unknown)
        {
            var planet = ProcessSingle(PlanetWith("p", "a", "b", "c"),
                MoonOf("p", "a", 100), MoonOf("p", "b", 200), MoonOf("p", "c", unknown));

            Assert.Equal(150, planet.AverageMoonTemperature);
            Assert.Equal(2, planet.MoonsWithTemperatureCount);
            Assert.Equal(3, planet.Moons.Count);
        }

        [Fact]
        public void AllTemperaturesMissing_AverageIsUnavailable()
        {
            var planet = ProcessSingle(PlanetWith("p", "a", "b"), MoonOf("p", "a", null), MoonOf("p", "b", 0));

            Assert.True(planet.HasMoons());
            Assert.Null(planet.AverageMoonTemperature);
        }

        [Fact]
        public void MoonsAreAssociatedWithTheirOwnParent()
        {
            var data = new SolarSystemDataProcessor().Process(
                new[] { PlanetWith("mars", "phobos"), PlanetWith("terre", "lune") },
                new[] { MoonOf("terre", "lune", 250), MoonOf("mars", "phobos", 233) });

            Assert.Equal("phobos", data.Planets[0].Moons.Single().Id);
            Assert.Equal(233, data.Planets[0].AverageMoonTemperature);
            Assert.Equal("lune", data.Planets[1].Moons.Single().Id);
            Assert.Equal(250, data.Planets[1].AverageMoonTemperature);
        }

        [Fact]
        public void MoonListedOnlyByPlanet_IsKeptWithUnknownTemperature()
        {
            var planet = ProcessSingle(PlanetWith("p", "a", "orphan"), MoonOf("p", "a", 100));

            Assert.Equal(new[] { "a", "orphan" }, planet.Moons.Select(m => m.Id));
            Assert.Equal(1, planet.MoonsWithTemperatureCount);
        }

        [Fact]
        public void MoonReferencingPlanetOnlyByItself_IsIncluded()
        {
            var planet = ProcessSingle(new PlanetDto { Id = "p" }, MoonOf("p", "a", 100));

            Assert.Equal(100, planet.AverageMoonTemperature);
        }

        [Fact]
        public void MoonListedFromBothSidesOrTwice_CountsOnce()
        {
            var planet = ProcessSingle(PlanetWith("p", "a", "a"), MoonOf("p", "a", 100));

            Assert.Single(planet.Moons);
        }

        [Fact]
        public void ParentRelTakesPrecedenceOverParentName()
        {
            var moon = new MoonDto
            {
                Id = "lune", AroundPlanet = "La Terre",
                AroundPlanetRel = "https://example.test/rest/bodies/terre", AvgTemp = 250
            };

            Assert.Equal(250, ProcessSingle(new PlanetDto { Id = "terre" }, moon).AverageMoonTemperature);
        }

        [Fact]
        public void DwarfPlanetMoons_StayInMoonListButJoinNoPlanet()
        {
            var data = new SolarSystemDataProcessor().Process(
                new[] { PlanetWith("terre", "lune") },
                new[] { MoonOf("terre", "lune", 250), MoonOf("pluton", "charon", 53) });

            Assert.Equal(2, data.Moons.Count);
            Assert.Equal(250, data.Planets.Single().AverageMoonTemperature);
        }

        [Fact]
        public void MoonMapping_PreservesMassAndReadsNestedApiFields()
        {
            const string json = @"{""bodies"":[{""id"":""lune"",""mass"":{""massValue"":7.346,""massExponent"":22},
                ""avgTemp"":250,""aroundPlanet"":{""planet"":""terre"",""rel"":""https://example.test/rest/bodies/terre""}},
                {""id"":""s2004s12"",""mass"":null,""aroundPlanet"":null}]}";

            var moons = JsonConvert.DeserializeObject<JsonResult<MoonDto>>(json).Bodies;

            Assert.Equal("terre", moons[0].AroundPlanet);
            var lune = new Moon(moons[0]);
            Assert.Equal(7.346f, lune.MassValue);
            Assert.Equal(22f, lune.MassExponent);
            Assert.Equal(250, lune.AverageTemperature);
            Assert.Null(new Moon(moons[1]).AverageTemperature);
        }

        [Fact]
        public void MultipleMoons_GravityIsAveraged()
        {
            var planet = ProcessSingle(PlanetWith("jupiter", "io", "europe", "ganymede"),
                MoonOf("jupiter", "io", null, 1.79), MoonOf("jupiter", "europe", null, 1.31),
                MoonOf("jupiter", "ganymede", null, 1.43));

            Assert.Equal(1.51, planet.AverageMoonGravity.Value, 6);
            Assert.Equal(3, planet.MoonsWithGravityCount);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0d)]
        [InlineData(-1d)]
        public void UnknownGravity_IsExcludedFromSumAndCount(double? unknown)
        {
            var planet = ProcessSingle(PlanetWith("p", "a", "b", "c"),
                MoonOf("p", "a", null, 1), MoonOf("p", "b", null, 2), MoonOf("p", "c", null, unknown));

            Assert.Equal(1.5, planet.AverageMoonGravity);
            Assert.Equal(2, planet.MoonsWithGravityCount);
            Assert.Equal(3, planet.Moons.Count);
        }

        [Fact]
        public void AllGravityMissing_AverageIsUnavailable()
        {
            var planet = ProcessSingle(PlanetWith("p", "a", "b"), MoonOf("p", "a", null), MoonOf("p", "b", null, 0));

            Assert.True(planet.HasMoons());
            Assert.Null(planet.AverageMoonGravity);
            Assert.Equal(0, planet.MoonsWithGravityCount);
        }

        [Fact]
        public void PlanetWithoutMoons_HasNoAverageGravity()
        {
            Assert.Null(ProcessSingle(new PlanetDto { Id = "venus" }).AverageMoonGravity);
        }

        [Fact]
        public void Gravity_IsReadFromTheApiResponse()
        {
            const string json = @"{""bodies"":[{""id"":""lune"",""gravity"":1.62},{""id"":""s2004s12"",""gravity"":0}]}";

            var moons = JsonConvert.DeserializeObject<JsonResult<MoonDto>>(json).Bodies;

            Assert.Equal(1.62, new Moon(moons[0]).Gravity);
            Assert.Null(new Moon(moons[1]).Gravity);
        }
    }
}
