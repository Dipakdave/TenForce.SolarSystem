using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using TenForce.SolarSystem.Configuration;

namespace TenForce.SolarSystem.Domain.Services.Http
{
    public class BearerTokenHandler : DelegatingHandler
    {
        private readonly SolarSystemApiOptions _options;

        public BearerTokenHandler(SolarSystemApiOptions options)
        {
            _options = options;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            return base.SendAsync(request, cancellationToken);
        }
    }
}
