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
        public float AverageMoonGravity
        {
            get => 0.0f;
        }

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
