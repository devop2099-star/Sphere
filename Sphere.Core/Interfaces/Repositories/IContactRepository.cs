using Sphere.Core.Entities;

namespace Sphere.Core.Interfaces.Repositories
{
    public interface IContactRepository
    {
        Task<List<Contact>> ObtenerContactosParaUsuarioAsync(long userId);
        Task<long?> BuscarIdPorTelefonoAsync(string numeroTelefono);
        Task GuardarApodoAsync(long idUsuarioActual, long idContacto, string apodo);
        Task<bool> EsContactoAgregadoAsync(long idUsuarioActual, long idContacto);
        Task RegistrarContactoConApodoAsync(long idUsuarioActual, long idNuevoContacto, string apodo);
        Task<long> CrearYRegistrarContactoDesdeNumeroAsync(long idUsuarioActual, string numeroTelefono, string apodo);
        Task<bool> ExisteEnNameRegisterAsync(long idSphUser);
        Task<long?> ObtenerIdSphUserDesdeIdUserAsync(long idUser);
    }
}
