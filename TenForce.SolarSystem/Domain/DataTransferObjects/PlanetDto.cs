using System.Collections.Generic;

namespace TenForce.SolarSystem.Domain.DataTransferObjects
{
    public class PlanetDto
    {
        public string Id { get; set; }
        // float is not precise enough for distances like 4498396441 km.
        public double SemiMajorAxis { get; set; }
        public ICollection<MoonDto> Moons { get; set; }
    }
}
