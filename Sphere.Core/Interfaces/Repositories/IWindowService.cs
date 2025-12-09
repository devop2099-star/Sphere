using Sphere.Core.Entities;

namespace Sphere.Core.Interfaces.Repositories
{
    public interface IWindowService
    {
        void ShowAddContactWindow(ResultadoBusqueda contact, long idSphUser);
    }
}
