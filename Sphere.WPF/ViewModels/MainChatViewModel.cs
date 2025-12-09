using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Win32;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using Sphere.Core.Interfaces.Services;
using Sphere.WPF.Messages;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Sphere.WPF.Views.ChatConf.ViewModels;
using Sphere.WPF.Views.ContactConf.ViewModels;
using Sphere.WPF.Views.GroupConf.ViewModels;
using System.IO;
using System.Windows.Threading;

namespace Sphere.WPF.ViewModels
{
    public partial class MainChatViewModel : ObservableObject, IRecipient<OpenImage>, IRecipient<ChatSelectedMessage>
    {
        private readonly IWhatsAppService _whatsAppService;
        private readonly Dispatcher _dispatcher;
        private readonly IChatRepository _chatRepository;
        private readonly IContactRepository _contactRepository;
        private readonly IFileUploaderService _fileUploaderService;

        [ObservableProperty]
        private ChatListViewModel _chatList;

        [ObservableProperty]
        private ContactosViewModel _contactos;

        [ObservableProperty]
        private ChatDetailViewModel? _chatActivo;
        [ObservableProperty]
        private ObservableObject? _infoPanelContent;
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsInfoPanelVisible))]
        private bool _mostrarInfoPanel;
        [ObservableProperty]
        private bool _isImageViewerVisible;
        [ObservableProperty]
        private string? _imagenSeleccionadaRuta;

        [ObservableProperty]
        private CreateGroupViewModel? _createGroupVM;

        [ObservableProperty]
        private bool _isCreateGroupPopupOpen;

        public bool IsInfoPanelVisible => MostrarInfoPanel && InfoPanelContent != null;

        public MainChatViewModel(IWhatsAppService whatsAppService, Dispatcher dispatcher, IChatRepository chatRepository, IContactRepository contactRepository, IFileUploaderService fileUploaderService)
        {
            _whatsAppService = whatsAppService;
            _dispatcher = dispatcher;
            _chatRepository = chatRepository;
            _contactRepository = contactRepository;
            _fileUploaderService = fileUploaderService;

            _chatList = new ChatListViewModel(chatRepository, new List<ChatPreviewModel>(), new List<FiltroModel>());
            _contactos = new ContactosViewModel(_contactRepository);

            _createGroupVM = new CreateGroupViewModel(_contactRepository, chatRepository);

            _whatsAppService.MensajeEntranteRecibido += OnMensajeDeWhatsAppRecibido;
            _whatsAppService.EstadoMensajeActualizado += OnEstadoMensajeActualizado;
            WeakReferenceMessenger.Default.Register<OpenImage>(this);
            WeakReferenceMessenger.Default.Register<CloseCreateGroupPopupMessage>(this, (r, m) => {
                IsCreateGroupPopupOpen = false;
            });
            WeakReferenceMessenger.Default.Register<ChatMadeOfficialMessage>(this, (r, m) =>
            {
                ((MainChatViewModel)r).ChatList.AnadirOActualizarChat(m.NewlyOfficialChat);
            });

            WeakReferenceMessenger.Default.Register<NewGroupCreatedMessage>(this, (r, m) =>
            {
                var viewModel = (MainChatViewModel)r;
                viewModel.ChatList.AnadirOActualizarChat(m.NewGroup);
            });
            WeakReferenceMessenger.Default.Register<ChatSelectedMessage>(this);

            Task.Run(async () => await _whatsAppService.IniciarServicioAsync());
        }

        public void Receive(ChatSelectedMessage message)
        {
            SeleccionarChat(message.SelectedChat);
        }

        [RelayCommand]
        private async Task OpenCreateGroupPopup()
        {
            if (CreateGroupVM != null)
            {
                await CreateGroupVM.LoadContactsAsync();
                IsCreateGroupPopupOpen = true;
            }
        }

        public async Task CargarDatosInicialesAsync()
        {
            Debug.WriteLine($"Iniciando CargarDatosInicialesAsync para el usuario ID: {UserSession.SphereUserId}");

            var filtrosDesdeDb = await _chatRepository.ObtenerFiltrosDeChatAsync();
            var chatsDesdeDb = await _chatRepository.CargarChatsAsync();
            ChatList = new ChatListViewModel(_chatRepository, chatsDesdeDb, filtrosDesdeDb);

            await Contactos.CargarContactosAsync();
        }

        private async void OnMensajeDeWhatsAppRecibido(MensajeModel nuevoMensaje)
        {
            await _dispatcher.InvokeAsync(async () =>
            {
                if (string.IsNullOrEmpty(nuevoMensaje.NumeroRemitente)) return;

                long? contactId = await _contactRepository.BuscarIdPorTelefonoAsync(nuevoMensaje.NumeroRemitente);

                ChatPreviewModel? chat = null;

                if (contactId.HasValue)
                {
                    chat = ChatList.Chats.FirstOrDefault(c => c.ContactoId == contactId.Value);
                }

                if (chat == null)
                {
                    chat = ChatList.Chats.FirstOrDefault(c => c.Nombre == nuevoMensaje.NumeroRemitente);
                }

                if (chat == null)
                {
                    chat = new ChatPreviewModel
                    {
                        ChatId = 0,
                        ContactoId = contactId ?? 0,
                        Nombre = nuevoMensaje.NumeroRemitente,
                        TipoChat = "WhatsApp",
                        ImagenRuta = "Assets/Img/contacto2.jpg"
                    };

                    ChatList.AnadirOActualizarChat(chat);
                }

                chat.Mensajes.Add(nuevoMensaje);
                chat.ActualizarVistaPrevia(nuevoMensaje);
                ChatList.RefrescarOrdenChats();

                if (contactId.HasValue)
                {
                    bool eraUnChatNuevoParaLaBD = chat.ChatId == 0;
                    await _chatRepository.AsegurarChatYGuardarMensajeAsync(chat, nuevoMensaje, creadoPorMi: false);
                    if (eraUnChatNuevoParaLaBD && chat.ChatId != 0)
                    {
                        ChatList.AnadirOActualizarChat(chat);
                    }
                }
                else
                {
                    Debug.WriteLine($"Mensaje de número desconocido ({nuevoMensaje.NumeroRemitente}). Se muestra en UI, no se guarda en BD.");
                }
            });
        }

        public void NotificarMensajeEnviado(ChatPreviewModel chatActualizado)
        {
            ChatList.RefrescarOrdenChats();
        }

        private async Task<long?> ObtenerIdDeUsuarioPorTelefono(string numeroTelefono)
        {
            await Task.Delay(5);
            if (numeroTelefono != null && numeroTelefono.Contains("12345"))
            {
                return 99;
            }
            return null;
        }

        private void OnEstadoMensajeActualizado(string id, string nuevoEstado)
        {
        }

        public void Receive(OpenImage message)
        {
            ImagenSeleccionadaRuta = message.Value;
            IsImageViewerVisible = true;
        }

        [RelayCommand]
        private void CerrarVisorDeImagen()
        {
            IsImageViewerVisible = false;
            ImagenSeleccionadaRuta = null;
        }

        [RelayCommand]
        private void DescargarImagenActual()
        {
            if (string.IsNullOrEmpty(ImagenSeleccionadaRuta)) return;

            var dialog = new SaveFileDialog
            {
                FileName = Path.GetFileName(ImagenSeleccionadaRuta),
                Filter = "Archivo de Imagen|*.jpg;*.jpeg;*.png;*.gif;*.bmp"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    File.Copy(ImagenSeleccionadaRuta, dialog.FileName, true);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error al descargar imagen: {ex.Message}");
                }
            }
        }

        [RelayCommand]
        private async Task SeleccionarChat(ChatPreviewModel? chatSeleccionado)
        {
            if (chatSeleccionado == null)
            {
                ChatActivo = null;
                InfoPanelContent = null;
                MostrarInfoPanel = false;
                return;
            }

            ChatActivo = new ChatDetailViewModel(chatSeleccionado, _whatsAppService, _chatRepository, _fileUploaderService, this);

            if (InfoPanelContent is ContactoInfoViewModel oldInfoVM)
            {
                oldInfoVM.ApodoActualizado -= SincronizarApodo;
            }

            if (string.Equals(chatSeleccionado.TipoChat, "Grupo", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(chatSeleccionado.TipoChat, "Grupos", StringComparison.OrdinalIgnoreCase))
            {
                var infoGroupVM = new InfoGroupViewModel(_chatRepository);
                await infoGroupVM.LoadGroupInfoAsync(chatSeleccionado.ChatId);
                InfoPanelContent = infoGroupVM;
            }
            else
            {
                var infoContactoVM = await ContactoInfoViewModel.CreateAsync(chatSeleccionado, _contactRepository, _chatRepository);
                infoContactoVM.ApodoActualizado += SincronizarApodo;
                InfoPanelContent = infoContactoVM;
            }
        }

        [RelayCommand]
        private void MostrarInfo()
        {
            MostrarInfoPanel = !MostrarInfoPanel;
        }

        [RelayCommand]
        private void OcultarInfo()
        {
            MostrarInfoPanel = false;
        }

        [RelayCommand]
        private async Task AbrirChatDesdeContacto(Contact? contacto)
        {
            if (contacto == null) return;

            var chatCorrespondiente = ChatList.Chats.FirstOrDefault(c => c.ContactoId == contacto.IdSphUser);

            if (chatCorrespondiente != null)
            {
                await SeleccionarChat(chatCorrespondiente);
            }
            else
            {
                var nuevoChat = new ChatPreviewModel
                {
                    ContactoId = contacto.IdSphUser,
                    Nombre = contacto.Nombre,
                    Apodo = contacto.Apodo,
                    ImagenRuta = contacto.ImagenRuta,
                    Mensajes = new ObservableCollection<MensajeModel>(),
                    TipoChat = "Nexus"
                };

                await SeleccionarChat(nuevoChat);
            }
        }

        private void SincronizarApodo(ChatPreviewModel chatActualizado)
        {
            var chatEnLista = ChatList.Chats.FirstOrDefault(c => c.ContactoId == chatActualizado.ContactoId);
            if (chatEnLista != null)
            {
                chatEnLista.Apodo = chatActualizado.Apodo;
            }

            var contactoEnLista = Contactos.Contactos.FirstOrDefault(c => c.IdSphUser == chatActualizado.ContactoId);
            if (contactoEnLista != null)
            {
                contactoEnLista.Apodo = chatActualizado.Apodo;
            }
        }
    }
}
