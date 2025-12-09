using Sphere.Core.Entities;

namespace Sphere.Core.Interfaces.Repositories
{
    public interface IChatRepository
    {
        Task AsegurarChatYGuardarMensajeAsync(ChatPreviewModel chat, MensajeModel mensaje, bool creadoPorMi);
        Task SetPinStatusAsync(long userId, long chatId, bool isPinned);
        Task SetArchiveStatusAsync(long userId, long chatId, bool isArchived);
        Task<List<ChatPreviewModel>> CargarChatsAsync();
        Task<List<FiltroModel>> ObtenerFiltrosDeChatAsync();
        Task GuardarMensajeDeArchivoAsync(ChatPreviewModel chat, MensajeModel mensaje, string rutaArchivo);
        Task CrearChatConHistorialAsync(ChatPreviewModel chat);
        Task<ChatPreviewModel> CrearGrupoAsync(string nombre, string descripcion, string imagePath, List<long> participantIds);
        Task<GroupInfoModel?> ObtenerGrupoConIntegrantesAsync(long groupId);
        Task ActualizarDescripcionGrupoAsync(long groupId, string nuevaDescripcion);
        Task ActualizarEstadoAdminAsync(long groupId, long memberId, bool esAdmin);
        Task AñadirIntegrantesAsync(long groupId, List<long> nuevosMemberIds);
    }
}
