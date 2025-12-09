using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using Sphere.WPF.Messages;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;



namespace Sphere.WPF.Views.GroupConf.ViewModels
{
    public partial class CreateGroupViewModel : ObservableObject
    {
        private readonly IContactRepository _contactRepository;
        private readonly IChatRepository _chatRepository;

        [ObservableProperty]
        private string _groupName = "";

        [ObservableProperty]
        private string _groupDescription = "";

        [ObservableProperty]
        private string _groupImagePath = "pack://application:,,,/Resources/Images/default_group_avatar.png";

        public ObservableCollection<SelectableContactViewModel> AvailableContacts { get; }
        public ObservableCollection<SelectableContactViewModel> FilteredContacts { get; } = new();
        public ObservableCollection<SelectableContactViewModel> SelectedContacts { get; } = new();


        [ObservableProperty]
        private string _searchFilterText = string.Empty;

        public CreateGroupViewModel(IContactRepository contactRepository, IChatRepository chatRepository)
        {
            _contactRepository = contactRepository;
            _chatRepository = chatRepository;
            AvailableContacts = new ObservableCollection<SelectableContactViewModel>();
        }

        partial void OnSearchFilterTextChanged(string value)
        {
            FilteredContacts.Clear();

            var contactsToFilter = AvailableContacts;

            if (string.IsNullOrWhiteSpace(value))
            {
                foreach (var contact in contactsToFilter)
                {
                    FilteredContacts.Add(contact);
                }
            }
            else
            {
                var filtered = contactsToFilter
                    .Where(c => c.Name.Contains(value, StringComparison.OrdinalIgnoreCase));

                foreach (var contact in filtered)
                {
                    FilteredContacts.Add(contact);
                }
            }
        }

        public async Task LoadContactsAsync()
        {
            if (!UserSession.IsLoggedIn)
            {
                Debug.WriteLine("[FILTRO DEBUG] Error: No hay sesión de usuario activa.");
                return;
            }

            Debug.WriteLine($"[FILTRO DEBUG] Iniciando carga de contactos para el usuario ID: {UserSession.SphereUserId}...");

            AvailableContacts.Clear();
            FilteredContacts.Clear();
            SelectedContacts.Clear();

            var contactsFromDb = await _contactRepository.ObtenerContactosParaUsuarioAsync(UserSession.SphereUserId);

            Debug.WriteLine($"[FILTRO DEBUG] Contactos recibidos de la BD: {contactsFromDb.Count}");

            if (contactsFromDb.Any())
            {
                Debug.WriteLine("[FILTRO DEBUG] --- Lista de Contactos Recibidos ---");
                foreach (var contact in contactsFromDb)
                {
                    Debug.WriteLine($"[FILTRO DEBUG] Procesando: ID={contact.IdSphUser}, Nombre='{contact.NombreMostrado}'");

                    var selectableContact = new SelectableContactViewModel
                    {
                        ContactId = contact.IdSphUser,
                        Name = contact.NombreMostrado,
                        ImagePath = contact.ImagenRuta,
                        IsSelected = false
                    };

                    selectableContact.OnSelectionChanged = HandleContactSelectionChanged;
                    AvailableContacts.Add(selectableContact);
                }
            }

            foreach (var contact in AvailableContacts)
            {
                FilteredContacts.Add(contact);
            }
            Debug.WriteLine($"[FILTRO DEBUG] Conteo final -> AvailableContacts: {AvailableContacts.Count}, FilteredContacts: {FilteredContacts.Count}");
        }

        private void HandleContactSelectionChanged(SelectableContactViewModel contact)
        {
            if (contact.IsSelected && !SelectedContacts.Contains(contact))
            {
                SelectedContacts.Add(contact);
            }
            else if (!contact.IsSelected)
            {
                SelectedContacts.Remove(contact);
            }
        }

        [RelayCommand]
        private void RemoveSelectedContact(SelectableContactViewModel? contact)
        {
            if (contact != null)
            {
                contact.IsSelected = false;
            }

        }
        [RelayCommand]
        private void SelectGroupImage()
        {
        }

        [RelayCommand]
        private async Task CreateGroup()
        {
            if (string.IsNullOrWhiteSpace(GroupName))
            {
                MessageBox.Show("El nombre del grupo es obligatorio.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selectedContacts = AvailableContacts.Where(c => c.IsSelected).ToList();
            if (selectedContacts.Count == 0)
            {
                MessageBox.Show("Debes seleccionar al menos un participante.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var participantIds = selectedContacts.Select(c => c.ContactId).ToList();

            var newGroupChat = await _chatRepository.CrearGrupoAsync(GroupName, GroupDescription, GroupImagePath, participantIds);

            if (newGroupChat != null)
            {
                WeakReferenceMessenger.Default.Send(new NewGroupCreatedMessage(newGroupChat));
            }
            else
            {
                MessageBox.Show("No se pudo crear el grupo. Inténtelo de nuevo.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            ClosePopup();
        }

        [RelayCommand]
        private void ClosePopup()
        {
            WeakReferenceMessenger.Default.Send(new CloseCreateGroupPopupMessage());
        }
    }
    public class CloseCreateGroupPopupMessage { }
}
