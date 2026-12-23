using System;
using System.Collections.Generic;
using System.Linq;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.Objects;
using TenForce.SolarSystem.Domain.Services.Interfaces;
using TenForce.SolarSystem.Utilities;

namespace TenForce.SolarSystem.Domain.Services
{
    /// <inheritdoc />
    public class ScreenOutputService : IOutputService
    {
        public void OutputAllPlanetsAndTheirMoonsToConsole(IReadOnlyList<Planet> planets)
        {
            if (!planets.Any())
            {
                Console.WriteLine(OutputString.NoPlanetsFound);
                return;
            }

            var columnSizesForPlanets = new[] { 20, 20, 30, 20 };
            var columnLabelsForPlanets = new[]
            {
                OutputString.PlanetNumber, OutputString.PlanetId, OutputString.PlanetSemiMajorAxis,
                OutputString.TotalMoons
            };

            //The second moon's column needs the 2 extra '-' characters so that it's aligned with the planet's column.
            var columnSizesForMoons = new[] { 20, 70 + 2 };
            var columnLabelsForMoons = new[]
            {
                OutputString.MoonNumber, OutputString.MoonId
            };

            for (int i = 0, j = 1; i < planets.Count; i++, j++)
            {
                ConsoleWriter.CreateLine(columnSizesForPlanets);

                ConsoleWriter.CreateText(columnLabelsForPlanets, columnSizesForPlanets);

                ConsoleWriter.CreateText(
                    new[]
                    {
                        j.ToString(), CultureInfoUtility.TextInfo.ToTitleCase(planets[i].Id),
                        planets[i].SemiMajorAxis.ToString(),
                        planets[i].Moons.Count.ToString()
                    },
                    columnSizesForPlanets);

                ConsoleWriter.CreateLine(columnSizesForPlanets);
                ConsoleWriter.CreateText(columnLabelsForMoons, columnSizesForMoons);

                for (int k = 0, l = 1; k < planets[i].Moons.Count; k++, l++)
                {
                    ConsoleWriter.CreateText(
                        new[]
                        {
                            l.ToString(), CultureInfoUtility.TextInfo.ToTitleCase(planets[i].Moons.ElementAt(k).Id)
                        },
                        columnSizesForMoons);
                }

                ConsoleWriter.CreateLine(columnSizesForMoons);
                ConsoleWriter.CreateEmptyLines(2);
            }
        }

        public void OutputAllMoonsAndTheirMassToConsole(IReadOnlyList<Moon> moons)
        {
            if (!moons.Any())
            {
                Console.WriteLine(OutputString.NoMoonsFound);
                return;
            }

            var columnSizesForMoons = new[] { 20, 20, 30, 20 };
            var columnLabelsForMoons = new[]
            {
                OutputString.MoonNumber, OutputString.MoonId, OutputString.MoonMassExponent, OutputString.MoonMassValue
            };

            ConsoleWriter.CreateHeader(columnLabelsForMoons, columnSizesForMoons);

            for (int i = 0, j = 1; i < moons.Count; i++, j++)
            {
                ConsoleWriter.CreateText(
                    new[]
                    {
                        j.ToString(), CultureInfoUtility.TextInfo.ToTitleCase(moons[i].Id),
                        moons[i].MassExponent.ToString(), moons[i].MassValue.ToString()
                    },
                    columnSizesForMoons);
            }

            ConsoleWriter.CreateLine(columnSizesForMoons);
            ConsoleWriter.CreateEmptyLines(2);
        }

        public void OutputAllPlanetsAndTheirAverageMoonGravityToConsole(IReadOnlyList<Planet> planets)
        {
            if (!planets.Any())
            {
                Console.WriteLine(OutputString.NoMoonsFound);
                return;
            }

            var columnSizes = new[] { 20, 15, 18, 40 };
            var columnLabels = new[]
            {
                OutputString.PlanetId, OutputString.TotalMoons, OutputString.MoonsWithData,
                OutputString.PlanetMoonAverageGravity
            };

            ConsoleWriter.CreateHeader(columnLabels, columnSizes);

            foreach (var planet in planets)
            {
                ConsoleWriter.CreateText(
                    new[]
                    {
                        CultureInfoUtility.TextInfo.ToTitleCase(planet.Id),
                        planet.Moons.Count.ToString(),
                        planet.MoonsWithGravityCount.ToString(),
                        planet.HasMoons() ? MeasurementFormatter.Gravity(planet.AverageMoonGravity) : "-"
                    },
                    columnSizes);
            }

            ConsoleWriter.CreateLine(columnSizes);
            ConsoleWriter.CreateEmptyLines(2);
        }

        public void OutputAllPlanetsAndTheirAverageMoonTemperatureToConsole(IReadOnlyList<Planet> planets)
        {
            var planetsWithMoons = planets.Where(planet => planet.HasMoons()).ToArray();
            if (!planetsWithMoons.Any())
            {
                Console.WriteLine(OutputString.NoPlanetsWithMoonsFound);
                return;
            }

            var columnSizes = new[] { 20, 15, 18, 30 };
            var columnLabels = new[]
            {
                OutputString.PlanetId, OutputString.TotalMoons, OutputString.MoonsWithData,
                OutputString.PlanetMoonAverageTemperature
            };

            ConsoleWriter.CreateHeader(columnLabels, columnSizes);

            foreach (var planet in planetsWithMoons)
            {
                ConsoleWriter.CreateText(
                    new[]
                    {
                        CultureInfoUtility.TextInfo.ToTitleCase(planet.Id),
                        planet.Moons.Count.ToString(),
                        planet.MoonsWithTemperatureCount.ToString(),
                        MeasurementFormatter.Temperature(planet.AverageMoonTemperature)
                    },
                    columnSizes);
            }

            ConsoleWriter.CreateLine(columnSizes);
            ConsoleWriter.CreateEmptyLines(2);
        }
    }
}
