using TenForce.SolarSystem.Domain.DataTransferObjects;

namespace TenForce.SolarSystem.Domain.Objects
{
    public class Moon
    {
        public string Id { get; set; }
        public float MassValue { get; set; }
        public float MassExponent { get; set; }

        /// <summary>Mean temperature in Kelvin, or null when it is unknown.</summary>
        public double? AverageTemperature { get; set; }

        /// <summary>Surface gravity in m/s2, or null when it is unknown.</summary>
        public double? Gravity { get; set; }

        public Moon(MoonDto moonDto)
        {
            Id = moonDto.Id;
            MassValue = moonDto.MassValue;
            MassExponent = moonDto.MassExponent;

            // A mean temperature of 0 K or below is not physically possible, so such a value
            // is a placeholder for "not measured" and must not pull the average down.
            AverageTemperature = moonDto.AvgTemp > 0 ? moonDto.AvgTemp : null;
            Gravity = moonDto.Gravity > 0 ? moonDto.Gravity : null;
        }
    }
}
