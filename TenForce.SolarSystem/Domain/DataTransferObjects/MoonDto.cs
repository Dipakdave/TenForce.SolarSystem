using System.Linq;
using Newtonsoft.Json;
using TenForce.SolarSystem.Domain.DataTransferObjects.JsonObjects;

namespace TenForce.SolarSystem.Domain.DataTransferObjects
{
    //The converter is needed for this DTO. Because of the converter, all the properties need to get the JsonProperty annotation. 
    [JsonConverter(typeof(JsonPathConverter))]
    public class MoonDto
    {
        [JsonProperty("id")] public string Id { get; set; }

        //The property moon is used to set the Id property. 
        [JsonProperty("moon")]
        public string Moon
        {
            get => Id;
            set => Id = value;
        }

        //The path of the specific moon
        [JsonProperty("rel")] public string Rel { get; set; }
        public string URLId { get => Rel?.Split('/').Last(); }

        //The path to the nested property is created by using a dot. 
        [JsonProperty("mass.massValue")] public float MassValue { get; set; }
        [JsonProperty("mass.massExponent")] public float MassExponent { get; set; }

        // Mean temperature in Kelvin. Nullable, so that an absent value is not read as 0.
        [JsonProperty("avgTemp")] public double? AvgTemp { get; set; }

        // Surface gravity in m/s2. Like avgTemp, the API uses 0 for a value it does not have.
        [JsonProperty("gravity")] public double? Gravity { get; set; }

        [JsonProperty("aroundPlanet.planet")] public string AroundPlanet { get; set; }
        [JsonProperty("aroundPlanet.rel")] public string AroundPlanetRel { get; set; }
    }
}
