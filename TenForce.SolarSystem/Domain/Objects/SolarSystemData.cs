using System.Collections.Generic;

namespace TenForce.SolarSystem.Domain.Objects
{
    public class SolarSystemData
    {
        public IReadOnlyList<Planet> Planets { get; }
        public IReadOnlyList<Moon> Moons { get; }

        public SolarSystemData(IReadOnlyList<Planet> planets, IReadOnlyList<Moon> moons)
        {
            Planets = planets;
            Moons = moons;
        }
    }
}
