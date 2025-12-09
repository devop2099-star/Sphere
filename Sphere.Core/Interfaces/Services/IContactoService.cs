using Sphere.Core.Entities;

namespace Sphere.Core.Interfaces.Services
{
    public interface IContactoService
    {
        Task<List<Contact>> ObtenerContactosAsync(long userId);
    }
}
