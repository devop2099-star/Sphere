using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using Sphere.Infrastructure.Persistence;
using System.Diagnostics;

namespace Sphere.WPF.Views.ContactConf.ViewModels
{
    public partial class ContactoInfoViewModel : ObservableObject
    {
        public event Action<ChatPreviewModel> ApodoActualizado;
        public ChatPreviewModel Chat { get; }
        private readonly IContactRepository _contactRepository;
        private readonly IChatRepository _chatRepository;

        [ObservableProperty]
        private string _nombreEditado;

        [ObservableProperty]
        private bool _estaEditandoNombre;

        [ObservableProperty]
        private bool _esContactoNoRegistrado;

        [ObservableProperty]
        private string _infoContacto = string.Empty;
        public string ImagenRuta => Chat.ImagenRuta;
        public string UltimaConexion { get; }

        private ContactoInfoViewModel(ChatPreviewModel chat, IContactRepository contactRepository, IChatRepository chatRepository)
        {
            Chat = chat;
            _contactRepository = contactRepository;
            _chatRepository = chatRepository;
            _nombreEditado = Chat.NombreMostrado;
            UltimaConexion = $"Visto por última vez a las {chat.Hora}";
        }


        public static async Task<ContactoInfoViewModel> CreateAsync(ChatPreviewModel chat, IContactRepository contactRepository, IChatRepository chatRepository)
        {
            var viewModel = new ContactoInfoViewModel(chat, contactRepository, chatRepository);
            bool esAgregado = await contactRepository.EsContactoAgregadoAsync(UserSession.SphereUserId, chat.ContactoId);
            viewModel.EsContactoNoRegistrado = !esAgregado;

            if (chat.ContactoId != 0)
            {
                var (alias, info) = await UserDataService.GetProfileInfoAsync(chat.ContactoId);

                viewModel.InfoContacto = string.IsNullOrWhiteSpace(info) ? "Sin información." : info;
            }
            return viewModel;
        }

        [RelayCommand]
        private void EditarNombre()
        {
            NombreEditado = Chat.Apodo ?? Chat.Nombre;
            EstaEditandoNombre = true;
        }

        [RelayCommand]
        private async Task GuardarNombre()
        {
            if (string.IsNullOrWhiteSpace(NombreEditado) || NombreEditado.Length > 50) return;

            await _contactRepository.GuardarApodoAsync(UserSession.SphereUserId, Chat.ContactoId, NombreEditado);

            Chat.Apodo = NombreEditado;
            ApodoActualizado?.Invoke(Chat);
            EstaEditandoNombre = false;
        }

        [RelayCommand]
        private async Task GuardarNuevoContacto()
        {
            if (string.IsNullOrWhiteSpace(NombreEditado) || NombreEditado.Length > 50) return;
            try
            {
                if (Chat.ContactoId == 0)
                {
                    long nuevoContactoId = await _contactRepository.CrearYRegistrarContactoDesdeNumeroAsync(UserSession.SphereUserId, Chat.Nombre, NombreEditado);
                    Chat.ContactoId = nuevoContactoId;
                }
                else
                {
                    await _contactRepository.RegistrarContactoConApodoAsync(UserSession.SphereUserId, Chat.ContactoId, NombreEditado);
                }
                await _chatRepository.CrearChatConHistorialAsync(this.Chat);
                Chat.Apodo = NombreEditado;
                EsContactoNoRegistrado = false;
                ApodoActualizado?.Invoke(Chat);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Fallo al guardar nuevo contacto y su chat: {ex.Message}");
            }
        }

        [RelayCommand]
        private void CancelarEdicion() => EstaEditandoNombre = false;
    }
}
