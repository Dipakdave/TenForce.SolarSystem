using System.Globalization;
using TenForce.SolarSystem.Constants;

namespace TenForce.SolarSystem.Utilities
{
    public static class TemperatureFormatter
    {
        // Shared by console and file output, so both always show the same value regardless of the machine's locale.
        public static string Format(double? kelvin)
        {
            return kelvin?.ToString("F2", CultureInfo.InvariantCulture) ?? OutputString.NotAvailable;
        }
    }
}
