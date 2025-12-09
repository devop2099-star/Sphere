using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using System.Collections.ObjectModel;
using System.Diagnostics;


namespace Sphere.WPF.Views.GroupConf.ViewModels
{
    public partial class InfoGroupViewModel : ObservableObject
    {
        private readonly IChatRepository _chatRepository;
        private long _groupId;

        [ObservableProperty]
        private string _nombreGrupo = string.Empty;

        [ObservableProperty]
        private string _infoGrupo = "Sin descripción.";

        [ObservableProperty]
        private string _imagenRuta = "pack://application:,,,/Resources/Images/default_group_avatar.png";

        [ObservableProperty]
        private string _ultimaConexion = string.Empty;

        [ObservableProperty]
        private bool _isInEditMode;

        [ObservableProperty]
        private string _descripcionEditada = string.Empty;

        [ObservableProperty]
        private bool _usuarioActualEsAdmin;

        private string _originalDescripcion = string.Empty;

        [ObservableProperty]
        private AddMembersViewModel? _addMembersContent;


        public IAsyncRelayCommand GuardarDescripcionAsyncCommand { get; }

        public IAsyncRelayCommand<IntegranteViewModel> CambiarEstadoAdminCommand { get; }

        public ObservableCollection<IntegranteViewModel> Integrantes { get; }

        public InfoGroupViewModel(IChatRepository chatRepository)
        {
            _chatRepository = chatRepository;
            Integrantes = new ObservableCollection<IntegranteViewModel>();
            GuardarDescripcionAsyncCommand = new AsyncRelayCommand(GuardarDescripcionAsync);
            CambiarEstadoAdminCommand = new AsyncRelayCommand<IntegranteViewModel>(CambiarEstadoAdminAsync);
        }

        public async Task LoadGroupInfoAsync(long groupId)
        {
            _groupId = groupId;
            var groupData = await _chatRepository.ObtenerGrupoConIntegrantesAsync(groupId);

            if (groupData == null)
            {
                NombreGrupo = "Grupo no encontrado";
                return;
            }

            NombreGrupo = groupData.Nombre;
            InfoGrupo = !string.IsNullOrEmpty(groupData.Descripcion) ? groupData.Descripcion : "Sin descripción.";
            ImagenRuta = groupData.ImagenRuta;
            UltimaConexion = $"{groupData.Integrantes.Count} integrantes";

            Integrantes.Clear();
            foreach (var integranteModel in groupData.Integrantes)
            {
                var integranteVM = new IntegranteViewModel
                {
                    ContactId = integranteModel.IdSphUser,
                    Nombre = integranteModel.NombreMostrado,
                    ImagenRuta = integranteModel.ImagenRuta,
                    EsAdmin = integranteModel.EsAdmin,
                    Rol = integranteModel.EsAdmin ? "Admin" : "",
                    Status = integranteModel.Status,
                    EsUsuarioActual = integranteModel.IdSphUser == UserSession.SphereUserId
                };
                Integrantes.Add(integranteVM);
            }
            var usuarioActual = Integrantes.FirstOrDefault(i => i.ContactId == UserSession.SphereUserId);
            UsuarioActualEsAdmin = usuarioActual?.EsAdmin ?? false;
        }

        private async Task CambiarEstadoAdminAsync(IntegranteViewModel? integrante)
        {
            if (integrante == null) return;

            if (integrante.EsUsuarioActual && Integrantes.Count(i => i.EsAdmin) <= 1)
            {
                Debug.WriteLine("No puedes quitarte como admin si eres el único.");
                return;
            }

            bool nuevoEstadoAdmin = !integrante.EsAdmin;

            try
            {
                await _chatRepository.ActualizarEstadoAdminAsync(_groupId, integrante.ContactId, nuevoEstadoAdmin);

                integrante.EsAdmin = nuevoEstadoAdmin;
                integrante.Rol = nuevoEstadoAdmin ? "Admin" : "";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al cambiar estado de admin para {integrante.Nombre}: {ex.Message}");
            }
        }

        [RelayCommand]
        private void ActivarModoEdicion()
        {
            _originalDescripcion = InfoGrupo;
            DescripcionEditada = InfoGrupo;
            IsInEditMode = true;
        }

        [RelayCommand]
        private void CancelarEdicion()
        {
            IsInEditMode = false;
        }

        [RelayCommand]
        private void TestClick()
        {
            Debug.WriteLine("¡¡¡EL COMANDO DE PRUEBA FUNCIONA!!!");
        }

        private async Task GuardarDescripcionAsync()
        {
            Debug.WriteLine("--- [DEBUG GUARDAR] 1. Clic en Guardar detectado.");
            Debug.WriteLine($"[DEBUG GUARDAR]    -> Group ID: {_groupId}, Nueva Descripción: {DescripcionEditada}");

            try
            {
                await _chatRepository.ActualizarDescripcionGrupoAsync(_groupId, DescripcionEditada);

                Debug.WriteLine("[DEBUG GUARDAR] 2. Repositorio contactado con éxito.");

                InfoGrupo = DescripcionEditada;
                IsInEditMode = false;
                Debug.WriteLine("[DEBUG GUARDAR] 3. UI actualizada.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DEBUG GUARDAR] 🔥 ERROR al guardar en la base de datos: {ex.Message}");
            }
        }
    }
}
