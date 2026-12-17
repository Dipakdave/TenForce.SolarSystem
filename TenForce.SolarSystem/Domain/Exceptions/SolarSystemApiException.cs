using System;

namespace TenForce.SolarSystem.Domain.Exceptions
{
    // The message is shown to the user as is, so it must be actionable and must never contain the API key.
    public class SolarSystemApiException : Exception
    {
        public SolarSystemApiException(string message, Exception innerException = null)
            : base(message, innerException)
        {
        }
    }
}
