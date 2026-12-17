using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.DataTransferObjects;
using TenForce.SolarSystem.Domain.Services.Interfaces;

namespace TenForce.SolarSystem.Domain.Services
{
    /// <inheritdoc />
    public class PlanetService : IPlanetService
    {
        private readonly HttpClientService _httpClientService;

        public PlanetService(HttpClientService httpClientService)
        {
            _httpClientService = httpClientService;
        }

        public Task<IReadOnlyList<PlanetDto>> GetAllPlanetsAsync(CancellationToken cancellationToken = default)
        {
            return _httpClientService.GetBodiesAsync<PlanetDto>(
                UriPath.GetAllPlanetsWithMoonsQueryParameters, cancellationToken);
        }
    }
}
