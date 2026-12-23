using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TenForce.SolarSystem.Domain.DataTransferObjects;

namespace TenForce.SolarSystem.Domain.Objects
{
    public class Planet
    {
        public string Id { get; set; }
        public double SemiMajorAxis { get; set; }
        public ICollection<Moon> Moons { get; set; }
        /// <summary>
        /// Mean of the known gravity values (m/s2) of this planet's moons, handled like the temperature:
        /// moons without a value are left out, and the result is null when none of them has one.
        /// </summary>
        public double? AverageMoonGravity => Moons?.Average(moon => moon.Gravity);

        public int MoonsWithGravityCount => Moons?.Count(moon => moon.Gravity.HasValue) ?? 0;

        /// <summary>
        /// Mean of the known temperatures (Kelvin) of this planet's moons. Moons without a known
        /// temperature are left out of both the sum and the count. Null when no moon has a known temperature.
        /// </summary>
        public double? AverageMoonTemperature => Moons?.Average(moon => moon.AverageTemperature);

        public int MoonsWithTemperatureCount => Moons?.Count(moon => moon.AverageTemperature.HasValue) ?? 0;

        public Planet(PlanetDto planetDto)
        {
            Id = planetDto.Id;
            SemiMajorAxis = planetDto.SemiMajorAxis;
            Moons = new Collection<Moon>();
            if(planetDto.Moons != null)
            {
                foreach (MoonDto moonDto in planetDto.Moons)
                {
                    Moons.Add(new Moon(moonDto));
                }
            }
        }

        public Boolean HasMoons()
        {
            return (Moons != null && Moons.Count > 0);
        }
    }
}
