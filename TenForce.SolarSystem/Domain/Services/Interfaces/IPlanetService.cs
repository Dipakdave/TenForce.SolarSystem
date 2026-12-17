using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TenForce.SolarSystem.Domain.DataTransferObjects;

namespace TenForce.SolarSystem.Domain.Services.Interfaces
{
    ///<summary>
    /// A service that can be used to get data from the Solar System OpenData API<see href="https://api.le-systeme-solaire.net/"/>. 
    ///</summary>
    public interface IPlanetService
    {
        Task<IReadOnlyList<PlanetDto>> GetAllPlanetsAsync(CancellationToken cancellationToken = default);
    }
}
