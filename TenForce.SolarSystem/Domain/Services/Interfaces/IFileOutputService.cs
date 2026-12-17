using System.Threading;
using System.Threading.Tasks;
using TenForce.SolarSystem.Domain.Objects;

namespace TenForce.SolarSystem.Domain.Services.Interfaces
{
    ///<summary>
    /// An output service that writes data from the Solar System OpenData API to CSV files. 
    ///</summary>
    public interface IFileOutputService
    {
        Task WriteAllAsync(SolarSystemData data, CancellationToken cancellationToken = default);
    }
}
