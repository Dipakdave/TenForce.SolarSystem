using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.Objects;
using TenForce.SolarSystem.Domain.Services.Interfaces;
using TenForce.SolarSystem.Utilities;

namespace TenForce.SolarSystem.Domain.Services
{
    /// <inheritdoc />
    public class FileOutputService : IFileOutputService
    {
        private readonly string _outputFolder;

        public FileOutputService(string outputFolder)
        {
            _outputFolder = outputFolder;
        }

        public async Task WriteAllAsync(SolarSystemData data, CancellationToken cancellationToken = default)
        {
            if (!Directory.Exists(_outputFolder))
            {
                Directory.CreateDirectory(_outputFolder);
                Console.WriteLine($"{OutputString.FolderCreated}{_outputFolder}");
            }

            await WriteFileAsync(PathName.AllPlanetsAndTheirMoonsFile, PlanetsAndTheirMoons(data.Planets), cancellationToken);
            await WriteFileAsync(PathName.AllMoonsAndTheirMassFile, MoonsAndTheirMass(data.Moons), cancellationToken);
            await WriteFileAsync(PathName.AllPlanetsAndTheirAverageMoonTemperatureFile,
                PlanetsAndTheirAverageMoonTemperature(data.Planets), cancellationToken);
            await WriteFileAsync(PathName.AllPlanetsAndTheirAverageMoonGravityFile,
                PlanetsAndTheirAverageMoonGravity(data.Planets), cancellationToken);
        }

        private static IEnumerable<string[]> PlanetsAndTheirMoons(IReadOnlyList<Planet> planets)
        {
            yield return new[]
            {
                OutputString.PlanetId, OutputString.PlanetSemiMajorAxis, OutputString.TotalMoons, OutputString.MoonId
            };

            foreach (var planet in planets)
            {
                var planetColumns = new[] { Name(planet.Id), Number(planet.SemiMajorAxis), Number(planet.Moons.Count) };
                if (!planet.HasMoons())
                {
                    yield return planetColumns.Append(string.Empty).ToArray();
                }

                foreach (var moon in planet.Moons)
                {
                    yield return planetColumns.Append(Name(moon.Id)).ToArray();
                }
            }
        }

        private static IEnumerable<string[]> MoonsAndTheirMass(IReadOnlyList<Moon> moons)
        {
            yield return new[] { OutputString.MoonId, OutputString.MoonMassExponent, OutputString.MoonMassValue };

            foreach (var moon in moons)
            {
                yield return new[] { Name(moon.Id), Number(moon.MassExponent), Number(moon.MassValue) };
            }
        }

        private static IEnumerable<string[]> PlanetsAndTheirAverageMoonTemperature(IReadOnlyList<Planet> planets)
        {
            yield return new[]
            {
                OutputString.PlanetId, OutputString.TotalMoons, OutputString.MoonsWithData,
                OutputString.PlanetMoonAverageTemperature
            };

            foreach (var planet in planets.Where(planet => planet.HasMoons()))
            {
                yield return new[]
                {
                    Name(planet.Id), Number(planet.Moons.Count), Number(planet.MoonsWithTemperatureCount),
                    MeasurementFormatter.Temperature(planet.AverageMoonTemperature)
                };
            }
        }

        private static IEnumerable<string[]> PlanetsAndTheirAverageMoonGravity(IReadOnlyList<Planet> planets)
        {
            yield return new[]
            {
                OutputString.PlanetId, OutputString.TotalMoons, OutputString.MoonsWithData,
                OutputString.PlanetMoonAverageGravity
            };

            foreach (var planet in planets.Where(planet => planet.HasMoons()))
            {
                yield return new[]
                {
                    Name(planet.Id), Number(planet.Moons.Count), Number(planet.MoonsWithGravityCount),
                    MeasurementFormatter.Gravity(planet.AverageMoonGravity)
                };
            }
        }

        private async Task WriteFileAsync(string fileName, IEnumerable<string[]> rows, CancellationToken cancellationToken)
        {
            var path = Path.Combine(_outputFolder, fileName);
            var content = new StringBuilder();
            foreach (var row in rows)
            {
                content.AppendLine(string.Join(",", row.Select(Escape)));
            }

            // The BOM makes Excel read accented names correctly.
            await File.WriteAllTextAsync(path, content.ToString(), new UTF8Encoding(true), cancellationToken);
            Console.WriteLine($"{OutputString.FileCreated}{path}");
        }

        private static string Name(string id)
        {
            return id == null ? string.Empty : CultureInfoUtility.TextInfo.ToTitleCase(id);
        }

        // A locale with a decimal comma would otherwise split one number over two CSV columns.
        private static string Number(IFormattable value)
        {
            return value.ToString(null, CultureInfo.InvariantCulture);
        }

        private static string Escape(string field)
        {
            return field.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0
                ? field
                : $"\"{field.Replace("\"", "\"\"")}\"";
        }
    }
}
