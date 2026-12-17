using System.Collections.ObjectModel;

namespace TenForce.SolarSystem.Domain.DataTransferObjects.JsonObjects
{
    public class JsonResult<T>
    {
        public Collection<T> Bodies { get; set; }
    }
}
