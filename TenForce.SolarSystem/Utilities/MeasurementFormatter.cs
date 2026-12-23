using System.Globalization;
using TenForce.SolarSystem.Constants;

namespace TenForce.SolarSystem.Utilities
{
    // Shared by console and file output, so both always show the same value regardless of the machine's locale.
    public static class MeasurementFormatter
    {
        public static string Temperature(double? kelvin)
        {
            return Format(kelvin, "F2");
        }

        // Small moons have tiny values (Phobos is 0.0057), which two decimals would round to 0.00.
        public static string Gravity(double? metersPerSecondSquared)
        {
            return Format(metersPerSecondSquared, "F4");
        }

        private static string Format(double? value, string format)
        {
            return value?.ToString(format, CultureInfo.InvariantCulture) ?? OutputString.NotAvailable;
        }
    }
}
