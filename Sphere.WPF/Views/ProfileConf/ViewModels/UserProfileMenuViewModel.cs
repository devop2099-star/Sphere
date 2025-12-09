using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using Sphere.Infrastructure.Persistence;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;

namespace Sphere.WPF.Views.ProfileConf.ViewModels
{
    public partial class UserProfileMenuViewModel : ObservableObject
    {
        private readonly IContactRepository _contactRepository;
        private long? _idSphUser;
        private string _originalAlias = string.Empty;
        private string _originalInfo = string.Empty;
        private bool _isInitialStatusLoad = true;

        [ObservableProperty]
        private string _alias = string.Empty;

        [ObservableProperty]
        private string _info = string.Empty;

        [ObservableProperty]
        private bool _isInEditMode = false;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private ObservableCollection<UserStatus> _statusOptions;

        [ObservableProperty]
        private UserStatus? _selectedStatus;

        public UserProfileMenuViewModel(IContactRepository contactRepository)
        {
            _contactRepository = contactRepository;

            StatusOptions = new ObservableCollection<UserStatus>();
            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            if (!UserSession.IsLoggedIn) return;

            _idSphUser = await _contactRepository.ObtenerIdSphUserDesdeIdUserAsync(UserSession.ApiUserId);

            if (!_idSphUser.HasValue)
            {
                Debug.WriteLine("CRITICAL PROFILE ERROR: No se pudo obtener el id_sph_user. El perfil no funcionará.");
                return;
            }

            LoadUserProfileData();
            LoadStatusDataAsync();
        }


        private async void LoadStatusDataAsync()
        {
            if (!_idSphUser.HasValue) return;

            Debug.WriteLine("--- [DEBUG STATUS] Cargando datos de estado del perfil... ---");
            try
            {
                var statuses = await UserDataService.GetAllStatusTypesAsync();
                Debug.WriteLine($"[DEBUG STATUS] GetAllStatusTypesAsync devolvió {statuses.Count} opciones de estado.");
                StatusOptions.Clear();
                foreach (var status in statuses)
                {
                    StatusOptions.Add(status);
                    Debug.WriteLine($"[DEBUG STATUS] -> Añadida opción: ID={status.IdSttyp}, Nombre='{status.Name}', Color='{status.ColorHex}'");
                }

                var currentStatusId = await UserDataService.GetUserCurrentStatusIdAsync(_idSphUser.Value);

                if (currentStatusId.HasValue)
                {
                    Debug.WriteLine($"[DEBUG STATUS] El ID del estado actual del usuario es: {currentStatusId.Value}");
                    SelectedStatus = StatusOptions.FirstOrDefault(s => s.IdSttyp == currentStatusId.Value);
                    if (SelectedStatus != null)
                    {
                        Debug.WriteLine($"[DEBUG STATUS] ? Estado encontrado y seleccionado en el ComboBox: '{SelectedStatus.Name}'");
                    }
                    else
                    {
                        Debug.WriteLine("[DEBUG STATUS] ?? ADVERTENCIA: El usuario tiene un ID de estado, ¡pero no se encontró una opción correspondiente en la lista!");
                    }
                }
                else
                {
                    Debug.WriteLine("[DEBUG STATUS] ?? El usuario no tiene un estado actual definido en la base de datos.");
                    SelectedStatus = null;
                }

                await Task.Delay(100);
                _isInitialStatusLoad = false;
                Debug.WriteLine("--- [DEBUG STATUS] Carga de datos de estado del perfil finalizada. ---");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DEBUG STATUS] ?? ERROR CRÍTICO al cargar datos de estado: {ex.Message}");
            }
        }
        async partial void OnSelectedStatusChanged(UserStatus? value)
        {
            if (_isInitialStatusLoad || value == null || !_idSphUser.HasValue) return;

            try
            {
                await UserDataService.SetUserStatusAsync(_idSphUser.Value, value.IdSttyp);
                Debug.WriteLine($"Estado actualizado a: {value.Name}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"No se pudo guardar el nuevo estado: {ex.Message}");
            }
        }

        private async void LoadUserProfileData()
        {
            if (!_idSphUser.HasValue) return;

            var (loadedAlias, loadedInfo) = await UserDataService.GetProfileInfoAsync(_idSphUser.Value);
            Alias = loadedAlias;
            Info = loadedInfo;

            UserProfile.alias = loadedAlias;
            UserProfile.info = loadedInfo;
        }

        [RelayCommand]
        private void ActivarModoEdicion()
        {
            StatusMessage = string.Empty;
            _originalAlias = Alias;
            _originalInfo = Info;
            IsInEditMode = true;
        }

        [RelayCommand]
        private void CancelarEdicion()
        {
            Alias = _originalAlias;
            Info = _originalInfo;
            IsInEditMode = false;
        }

        [RelayCommand]
        private async Task GuardarCambios()
        {
            if (!_idSphUser.HasValue) return;

            if (Alias == _originalAlias && Info == _originalInfo)
            {
                IsInEditMode = false;
                return;
            }

            try
            {
                await UserDataService.UpdateProfileAsync(_idSphUser.Value, Alias, Info);
                UserProfile.alias = Alias;
                UserProfile.info = Info;
                _originalAlias = Alias;
                _originalInfo = Info;

                StatusMessage = "Guardado ?";
                IsInEditMode = false;

                await Task.Delay(2000);
                StatusMessage = string.Empty;
            }
            catch (Exception ex)
            {
                StatusMessage = "Error al guardar.";
                Debug.WriteLine($"Error al guardar perfil: {ex.Message}");
            }
        }

        [RelayCommand]
        private void AbrirAjustes() => MessageBox.Show("Abriendo ajustes...");

        [RelayCommand]
        private void CambiarTema() => MessageBox.Show("Cambiando tema...");

        [RelayCommand]
        private void MostrarAyuda() => MessageBox.Show("Mostrando ayuda...");
    }
}
