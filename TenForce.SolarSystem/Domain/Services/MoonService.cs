using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TenForce.SolarSystem.Constants;
using TenForce.SolarSystem.Domain.DataTransferObjects;
using TenForce.SolarSystem.Domain.Services.Interfaces;

namespace TenForce.SolarSystem.Domain.Services
{
    /// <inheritdoc />
    public class MoonService : IMoonService
    {
        private readonly HttpClientService _httpClientService;

        public MoonService(HttpClientService httpClientService)
        {
            _httpClientService = httpClientService;
        }

        public Task<IReadOnlyList<MoonDto>> GetAllMoonsAsync(CancellationToken cancellationToken = default)
        {
            return _httpClientService.GetBodiesAsync<MoonDto>(UriPath.GetAllMoonsQueryParameters, cancellationToken);
        }
    }
}
