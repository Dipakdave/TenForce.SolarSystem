using System;
using System.Collections.Generic;
using System.Linq;
using TenForce.SolarSystem.Domain.DataTransferObjects;
using TenForce.SolarSystem.Domain.Objects;
using TenForce.SolarSystem.Domain.Services.Interfaces;

namespace TenForce.SolarSystem.Domain.Services
{
    /// <inheritdoc />
    public class SolarSystemDataProcessor : ISolarSystemDataProcessor
    {
        public SolarSystemData Process(IReadOnlyList<PlanetDto> planetDtos, IReadOnlyList<MoonDto> moonDtos)
        {
            var knownMoons = moonDtos.Where(moon => !string.IsNullOrEmpty(moon.Id)).ToArray();

            var moonsById = knownMoons
                .GroupBy(moon => moon.Id, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

            var moonsByParent = knownMoons
                .Where(moon => ParentId(moon) != null)
                .ToLookup(ParentId, StringComparer.OrdinalIgnoreCase);

            var planets = planetDtos
                .Select(planet => new Planet(new PlanetDto
                {
                    Id = planet.Id,
                    SemiMajorAxis = planet.SemiMajorAxis,
                    Moons = ResolveMoons(planet, moonsById, moonsByParent[planet.Id ?? string.Empty])
                }))
                .ToArray();

            return new SolarSystemData(planets, moonDtos.Select(moon => new Moon(moon)).ToArray());
        }

        // The relationship is published from both sides. Taking the union keeps a moon that only one
        // side mentions, and keying on the id keeps a moon that both sides mention from counting twice.
        private static ICollection<MoonDto> ResolveMoons(
            PlanetDto planet, IDictionary<string, MoonDto> moonsById, IEnumerable<MoonDto> moonsPointingAtPlanet)
        {
            var resolved = new List<MoonDto>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var reference in planet.Moons ?? Array.Empty<MoonDto>())
            {
                var id = reference.URLId ?? reference.Id;
                if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;

                resolved.Add(moonsById.TryGetValue(id, out var moon) ? moon : new MoonDto { Id = id });
            }

            resolved.AddRange(moonsPointingAtPlanet.Where(moon => seen.Add(moon.Id)));
            return resolved;
        }

        private static string ParentId(MoonDto moon)
        {
            // rel is the URL of the parent body and therefore ends in its id.
            var fromRel = moon.AroundPlanetRel?.TrimEnd('/').Split('/').Last();
            return string.IsNullOrEmpty(fromRel) ? moon.AroundPlanet : fromRel;
        }
    }
}
