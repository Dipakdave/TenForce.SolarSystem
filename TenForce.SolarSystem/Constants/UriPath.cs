namespace TenForce.SolarSystem.Constants
{
    public static class UriPath
    {
        public const string BaseUri = "https://api.le-systeme-solaire.net";
        private const string BodiesUri = "/rest/bodies";

        // Field names are case sensitive: it is semimajorAxis, with a lowercase "m".
        public const string GetAllPlanetsWithMoonsQueryParameters =
            BodiesUri + "?data=id,semimajorAxis,moons,moon,rel&filter[]=isPlanet,neq,false";

        // Filter on bodyType. A filter like aroundPlanet,gt,null is compared as text by the API
        // and silently skips the moons of Jupiter, Mars and Neptune.
        public const string GetAllMoonsQueryParameters = BodiesUri +
            "?data=id,mass,massValue,massExponent,avgTemp,gravity,aroundPlanet,planet,rel&filter[]=bodyType,eq,Moon";
    }
}
