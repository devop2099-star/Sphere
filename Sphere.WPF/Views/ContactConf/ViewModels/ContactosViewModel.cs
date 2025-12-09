using CommunityToolkit.Mvvm.ComponentModel;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace Sphere.WPF.Views.ContactConf.ViewModels
{
    public partial class ContactosViewModel : ObservableObject
    {
        private readonly IContactRepository _contactRepository;
        public ObservableCollection<Contact> Contactos { get; } = new ObservableCollection<Contact>();

        public ContactosViewModel(IContactRepository contactRepository)
        {
            _contactRepository = contactRepository;
        }

        public async Task CargarContactosAsync()
        {
            if (!UserSession.IsLoggedIn)
            {
                Debug.WriteLine("[ContactosViewModel] Carga de contactos omitida: El usuario no está logueado.");
                return;
            }

            Debug.WriteLine($"[ContactosViewModel] Llamando a CargarContactosAsync para el usuario API ID: {UserSession.ApiUserId}");
            Contactos.Clear();
            try
            {
                var contactosDesdeDb = await _contactRepository.ObtenerContactosParaUsuarioAsync(UserSession.ApiUserId);

                Debug.WriteLine($"[ContactosViewModel] El repositorio devolvió {contactosDesdeDb.Count} contactos.");

                foreach (var contacto in contactosDesdeDb)
                {
                    Contactos.Add(contacto);
                }
            }
            catch (System.Exception ex)
            {
                Debug.WriteLine($"[ContactosViewModel] Error CRÍTICO al cargar contactos: {ex.Message}");
            }
        }
    }
}
