using System.Collections.Generic;
using TenForce.SolarSystem.Domain.DataTransferObjects;
using TenForce.SolarSystem.Domain.Objects;

namespace TenForce.SolarSystem.Domain.Services.Interfaces
{
    ///<summary>
    /// Combines the planets and moons returned by the API into domain objects. Performs no I/O. 
    ///</summary>
    public interface ISolarSystemDataProcessor
    {
        SolarSystemData Process(IReadOnlyList<PlanetDto> planetDtos, IReadOnlyList<MoonDto> moonDtos);
    }
}
