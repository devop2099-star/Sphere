using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using System.Collections.ObjectModel;

namespace Sphere.WPF.Views.ChatConf.ViewModels
{
    public  partial class ChatListViewModel : ObservableObject
    {
        private readonly List<ChatPreviewModel> _todosLosChats;
        public ObservableCollection<ChatPreviewModel> Chats { get; } = new();
        public ObservableCollection<FiltroModel> Filtros { get; } = new();

        [ObservableProperty]
        private FiltroModel? _filtroSeleccionado;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private ChatPreviewModel? _chatSeleccionado;

        private readonly IChatRepository _chatRepository;

        public ChatListViewModel(IChatRepository chatRepository, List<ChatPreviewModel> chatsIniciales, List<FiltroModel> filtros)
        {
            _chatRepository = chatRepository;
            _todosLosChats = new List<ChatPreviewModel>(chatsIniciales);

            foreach (var filtro in filtros)
            {
                Filtros.Add(filtro);
            }

            if (Filtros.Any())
            {
                AplicarFiltro(Filtros.First());
            }
        }

        [RelayCommand]
        private void SelectChat(ChatPreviewModel? chat)
        {
            if (chat == null) return;

            if (ChatSeleccionado != null)
            {
                ChatSeleccionado.IsSelected = false;
            }

            chat.IsSelected = true;
            ChatSeleccionado = chat;
            WeakReferenceMessenger.Default.Send(new ChatSelectedMessage(chat));
        }

        public void RefrescarOrdenChats()
        {
            AplicarFiltrosYBusqueda();
        }

        public void AnadirOActualizarChat(ChatPreviewModel chatActualizado)
        {
            ChatPreviewModel chatTemporal = null;
            if (chatActualizado.ContactoId != 0)
            {
                chatTemporal = _todosLosChats.FirstOrDefault(c => c.ChatId == 0 && c.ContactoId == chatActualizado.ContactoId);
            }
            else
            {
                chatTemporal = _todosLosChats.FirstOrDefault(c => c.ChatId == 0 && c.Nombre == chatActualizado.Nombre);
            }

            if (chatTemporal != null)
            {
                _todosLosChats.Remove(chatTemporal);
            }

            var chatExistente = _todosLosChats.FirstOrDefault(c => c.ChatId != 0 && c.ChatId == chatActualizado.ChatId);

            if (chatExistente != null)
            {
                chatExistente.ActualizarVistaPrevia(chatActualizado.Mensajes.LastOrDefault());
            }
            else
            {
                _todosLosChats.Add(chatActualizado);
            }

            RefrescarOrdenChats();
        }

        partial void OnSearchTextChanged(string value)
        {
            AplicarFiltrosYBusqueda();
        }

        [RelayCommand]
        private void AplicarFiltro(FiltroModel? filtro)
        {
            if (filtro == null || filtro == FiltroSeleccionado) return;
            FiltroSeleccionado = filtro;
            foreach (var f in Filtros)
            {
                f.IsSelected = (f == filtro);
            }
            AplicarFiltrosYBusqueda();
        }

        private void AplicarFiltrosYBusqueda()
        {
            IEnumerable<ChatPreviewModel> chatsResultantes;

            // 1. PRIMER FILTRO: Por estado de archivado
            if (FiltroSeleccionado?.Nombre == "Archivados")
            {
                // Si el filtro es "Archivados", muestra SOLO los archivados
                chatsResultantes = _todosLosChats.Where(c => c.IsArchived);
            }
            else
            {
                // Para cualquier otro filtro ("Todos", "Nexus", etc.), muestra SOLO los NO archivados
                chatsResultantes = _todosLosChats.Where(c => !c.IsArchived);

                // 2. SEGUNDO FILTRO: Por tipo de chat (como ya lo tenías)
                if (FiltroSeleccionado != null && FiltroSeleccionado.Nombre != "Todos")
                {
                    chatsResultantes = chatsResultantes.Where(c => c.TipoChat == FiltroSeleccionado.Nombre);
                }
            }

            // 3. TERCER FILTRO: Por texto de búsqueda
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                chatsResultantes = chatsResultantes.Where(c =>
                    c.NombreMostrado.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            }

            // Limpia y llena la colección observable con los resultados ordenados
            Chats.Clear();
            foreach (var chat in chatsResultantes.OrderByDescending(c => c.IsPinned).ThenByDescending(c => c.Mensajes.LastOrDefault()?.Hora ?? DateTime.MinValue))
            {
                Chats.Add(chat);
            }
        }

        [RelayCommand]
        private void ToggleExpandChat(ChatPreviewModel? chat)
        {
            if (chat == null) return;

            bool shouldBeExpanded = !chat.EstaExpandido;

            foreach (var c in Chats.Where(c => c.EstaExpandido))
            {
                c.EstaExpandido = false;
            }

            chat.EstaExpandido = shouldBeExpanded;
        }


        [RelayCommand]
        private async Task PinChatAsync(ChatPreviewModel? chat)
        {
            if (chat == null) return;

            long currentUserId = UserSession.SphereUserId;

            chat.IsPinned = !chat.IsPinned;
            await _chatRepository.SetPinStatusAsync(currentUserId, chat.ChatId, chat.IsPinned);
            AplicarFiltrosYBusqueda();
        }


        [RelayCommand]
        private async Task ArchiveChatAsync(ChatPreviewModel? chat)
        {
            if (chat == null) return;
            chat.IsArchived = !chat.IsArchived;

            long currentUserId = UserSession.SphereUserId;
            await _chatRepository.SetArchiveStatusAsync(currentUserId, chat.ChatId, chat.IsArchived);

            AplicarFiltrosYBusqueda();
            chat.EstaExpandido = false;
        }

        [RelayCommand]
        private void MuteChat(ChatPreviewModel? chat)
        {
            if (chat == null) return;
            System.Diagnostics.Debug.WriteLine($"Silenciar chat: {chat.NombreMostrado}");
        }

        [RelayCommand]
        private void DeleteChat(ChatPreviewModel? chat)
        {
            if (chat == null) return;
            System.Diagnostics.Debug.WriteLine($"Borrar chat: {chat.NombreMostrado}");
        }
    }
}

public class ChatSelectedMessage
{
    public ChatPreviewModel SelectedChat { get; }
    public ChatSelectedMessage(ChatPreviewModel selectedChat)
    {
        SelectedChat = selectedChat;
    }
}