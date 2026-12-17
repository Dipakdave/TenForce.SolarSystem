using System.Collections.Generic;
using TenForce.SolarSystem.Domain.Objects;

namespace TenForce.SolarSystem.Domain.Services.Interfaces
{
    ///<summary>
    /// An output service that can show data from the Solar System OpenData API<see href="https://api.le-systeme-solaire.net/"/> to a user via the console. 
    ///</summary>
    public interface IOutputService
    {
        void OutputAllPlanetsAndTheirMoonsToConsole(IReadOnlyList<Planet> planets);
        void OutputAllMoonsAndTheirMassToConsole(IReadOnlyList<Moon> moons);
        void OutputAllPlanetsAndTheirAverageMoonGravityToConsole(IReadOnlyList<Planet> planets);
        void OutputAllPlanetsAndTheirAverageMoonTemperatureToConsole(IReadOnlyList<Planet> planets);
    }
}
