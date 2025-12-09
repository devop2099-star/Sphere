using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Sphere.WPF.Views.GroupConf.ViewModels
{
    public partial class AddMembersViewModel : ObservableObject
    {
        private readonly IContactRepository _contactRepository;
        private readonly IChatRepository _chatRepository;
        private readonly long _groupId;
        public Action? CloseAction { get; set; }
        public Action<bool>? OnMembersAdded { get; set; }

        public ObservableCollection<SelectableContactViewModel> AvailableContacts { get; } = new();
        public ObservableCollection<SelectableContactViewModel> FilteredContacts { get; } = new();
        public ObservableCollection<SelectableContactViewModel> SelectedContacts { get; } = new();

        [ObservableProperty]
        private string _searchFilterText = string.Empty;

        public AddMembersViewModel(IContactRepository contactRepository, IChatRepository chatRepository, long groupId, IEnumerable<long> existingMemberIds)
        {
            _contactRepository = contactRepository;
            _chatRepository = chatRepository;
            _groupId = groupId;
            _ = LoadContactsAsync(existingMemberIds);
        }

        partial void OnSearchFilterTextChanged(string value)
        {
            // (La misma lógica de filtro que ya corregimos antes)
            FilteredContacts.Clear();
            if (string.IsNullOrWhiteSpace(value))
            {
                foreach (var c in AvailableContacts) FilteredContacts.Add(c);
            }
            else
            {
                var filtered = AvailableContacts.Where(c => c.Name.Contains(value, StringComparison.OrdinalIgnoreCase));
                foreach (var c in filtered) FilteredContacts.Add(c);
            }
        }

        private async Task LoadContactsAsync(IEnumerable<long> existingMemberIds)
        {
            var contactsFromDb = await _contactRepository.ObtenerContactosParaUsuarioAsync(UserSession.SphereUserId);

            // FILTRAR los contactos que ya están en el grupo
            var newAvailableContacts = contactsFromDb
                .Where(c => !existingMemberIds.Contains(c.IdSphUser));

            AvailableContacts.Clear();
            foreach (var contact in newAvailableContacts)
            {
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

            OnSearchFilterTextChanged(string.Empty); // Cargar la lista inicial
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
            if (contact != null) contact.IsSelected = false;
        }

        [RelayCommand]
        private async Task AddMembers()
        {
            var selectedIds = SelectedContacts.Select(c => c.ContactId).ToList();
            if (!selectedIds.Any()) return;

            await _chatRepository.AñadirIntegrantesAsync(_groupId, selectedIds);

            OnMembersAdded?.Invoke(true); // Avisar que se añadieron miembros
            CloseAction?.Invoke(); // Cerrar la vista
        }

        [RelayCommand]
        private void Cancel()
        {
            CloseAction?.Invoke(); // Cerrar la vista
        }
    }
}
