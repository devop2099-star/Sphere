using Sphere.Core.Entities;

namespace Sphere.Core.Interfaces.Services
{
    public interface IWhatsAppService
    {
        event Action<MensajeModel> MensajeEntranteRecibido;
        event Action<string, string> EstadoMensajeActualizado;

        void SetMyNumber(string myNumber);
        Task IniciarServicioAsync();
        Task DetenerServicioAsync();
        Task<bool> EnviarMensajeTextoAsync(ChatPreviewModel chat, string texto);
    }
}
