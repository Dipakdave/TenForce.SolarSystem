namespace TenForce.SolarSystem.Constants
{
    public static class ExceptionMessage
    {
        public const string FileOutputOperationFailed = "The file output operation failed with the following error: ";

        public const string ScreenOutputOperationFailed =
            "The screen output operation failed with the following error: ";

        public const string ProcessingFailed = "An unexpected error occurred: ";

        public const string Cancelled = "The operation was cancelled.";

        public const string ApiKeyMissing =
            "No API key is configured. Get a free key at https://api.le-systeme-solaire.net/generatekey.html " +
            "and set it in the SOLAR_SYSTEM_API_KEY environment variable or in .NET user secrets (see README.md).";

        public const string ApiKeyRejected =
            "The API rejected the API key. Check the value of SOLAR_SYSTEM_API_KEY or request a new key at " +
            "https://api.le-systeme-solaire.net/generatekey.html";

        public const string InvalidBaseAddress =
            "SolarSystemApi:BaseAddress must be an absolute HTTPS URL (plain HTTP is allowed for localhost only).";

        public const string InvalidTimeout =
            "SolarSystemApi:TimeoutSeconds must be a whole number between 1 and 600.";

        public const string ApiBadRequest = "The API rejected the request as invalid (HTTP 400).";

        public const string ApiNotFound = "The API endpoint was not found (HTTP 404). Check the configured base address.";

        public const string ApiRateLimited = "The API is rate limiting requests (HTTP 429). Wait a moment and try again.";

        public const string ApiUnavailable = "The API is currently unavailable (server error). Try again later.";

        public const string ApiUnexpectedStatus = "The API returned an unexpected status code: ";

        public const string ApiUnreachable = "The API could not be reached. Check your internet connection and try again.";

        public const string ApiTimeout = "The API did not respond in time. Try again later.";

        public const string UnexpectedApiResponse = "The API returned a response that could not be understood.";
    }
}
