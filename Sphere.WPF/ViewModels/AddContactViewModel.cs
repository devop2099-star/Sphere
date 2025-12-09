using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using Sphere.Infrastructure.Persistence;
using System.Collections.ObjectModel;
using System.Windows;
using Sphere.WPF.Repositories;

namespace Sphere.WPF.ViewModels
{
    public partial class AddContactViewModel : ObservableObject
    {
        private bool _isClearingFilters = false;
        private bool _isClearingModalFilters = false;
        private readonly FiltroDataService _filtroDataService;
        private readonly ContactoDataService _contactoDataService;
        private readonly IWindowService _windowService;
        private long _idSphUserPrincipal;

        #region Propiedades para Búsqueda Principal (filterContact)
        [ObservableProperty] private ObservableCollection<OpcionCombo> _departamentos;
        [ObservableProperty] private ObservableCollection<OpcionCombo> _areas;
        [ObservableProperty] private ObservableCollection<OpcionCombo> _subAreas;
        [ObservableProperty] private ObservableCollection<OpcionCombo> _cargos;
        [ObservableProperty] private OpcionCombo _selectedDepartment;
        [ObservableProperty] private OpcionCombo _selectedArea;
        [ObservableProperty] private OpcionCombo _selectedSubArea;
        [ObservableProperty] private OpcionCombo _selectedCargo;
        [ObservableProperty] private string _textoBusquedaNombre;
        [ObservableProperty] private ObservableCollection<ResultadoBusqueda> _resultados;
        #endregion

        #region Propiedades para Asignación (addContact - Modal)
        [ObservableProperty] private ResultadoBusqueda _contactoPrincipal;
        [ObservableProperty] private ObservableCollection<OpcionCombo> _areasFiltroModal;
        [ObservableProperty] private OpcionCombo _selectedAreaModal;
        [ObservableProperty] private string _textoBusquedaNombreModal;
        [ObservableProperty] private ObservableCollection<ContactoAsignable> _resultadosFiltroModal;
        [ObservableProperty] private ObservableCollection<ContactoAsignable> _contactosAsignados;

        #endregion

        public AddContactViewModel()
        {
            _filtroDataService = new FiltroDataService();
            _contactoDataService = new ContactoDataService();
            _windowService = new WindowsService();

            Resultados = new ObservableCollection<ResultadoBusqueda>();
            Departamentos = new ObservableCollection<OpcionCombo>();
            Areas = new ObservableCollection<OpcionCombo>();
            SubAreas = new ObservableCollection<OpcionCombo>();
            Cargos = new ObservableCollection<OpcionCombo>();

            LoadInitialDataForMainView();
        }

        public AddContactViewModel(ResultadoBusqueda contact, long idSphUserPrincipal)
        {
            _filtroDataService = new FiltroDataService();
            _contactoDataService = new ContactoDataService();
            ContactoPrincipal = contact;
            _idSphUserPrincipal = idSphUserPrincipal;
            ResultadosFiltroModal = new ObservableCollection<ContactoAsignable>();
            ContactosAsignados = new ObservableCollection<ContactoAsignable>();

            ContactosAsignados.CollectionChanged += (s, e) => SyncAssignedStatus();

            LoadInitialDataForModal();
        }

        private void SyncAssignedStatus()
        {
            if (ResultadosFiltroModal == null) return;

            foreach (var resultado in ResultadosFiltroModal)
            {
                bool yaAsignado = ContactosAsignados.Any(c => c.IdUser == resultado.IdUser);
                resultado.IsAssigned = yaAsignado;
            }
        }


        private async void LoadInitialDataForMainView()
        {
            Departamentos = new ObservableCollection<OpcionCombo>(await _filtroDataService.ObtenerDepartamentosAsync());
        }


        private async void LoadInitialDataForModal()
        {
            AreasFiltroModal = new ObservableCollection<OpcionCombo>(await _filtroDataService.ObtenerAreasAsync(null));

            var asignadosPreviamente = await _contactoDataService.ObtenerContactosAsignadosAsync(_idSphUserPrincipal);

            foreach (var contacto in asignadosPreviamente)
            {
                ContactosAsignados.Add(contacto);
            }
        }

        [RelayCommand]
        private async Task Buscar()
        {
            Resultados = new ObservableCollection<ResultadoBusqueda>(await _filtroDataService.BuscarContactosAsync(
                SelectedDepartment, SelectedArea, SelectedSubArea, SelectedCargo, TextoBusquedaNombre
            ));
        }

        [RelayCommand]
        private void LimpiarFiltros()
        {
            _isClearingFilters = true;

            SelectedDepartment = null;
            SelectedArea = null;
            SelectedSubArea = null;
            SelectedCargo = null;
            TextoBusquedaNombre = string.Empty;
            Resultados.Clear();

            _isClearingFilters = false;
        }

        [RelayCommand]
        private async Task BuscarEnModal()
        {
            var resultadosBasicos = await _filtroDataService.BuscarContactosAsync(null, SelectedAreaModal, null, null, TextoBusquedaNombreModal);

            var tasks = resultadosBasicos.Select(async r =>
            {
                var idSphUser = await _contactoDataService.ObtenerIdSphUserAsync(r.IdUser);
                return new ContactoAsignable
                {
                    IdUser = r.IdUser,
                    NombreCompleto = r.NombreCompleto,
                    NombreArea = r.NombreArea,
                    IdSphUser = idSphUser
                };
            });

            var resultadosEnriquecidos = await Task.WhenAll(tasks);
            ResultadosFiltroModal = new ObservableCollection<ContactoAsignable>(resultadosEnriquecidos);
            SyncAssignedStatus();

        }

        [RelayCommand]
        private void LimpiarEnModal()
        {
            _isClearingModalFilters = true;

            SelectedAreaModal = null;
            TextoBusquedaNombreModal = string.Empty;
            ResultadosFiltroModal.Clear();

            _isClearingModalFilters = false;
        }

        [RelayCommand]
        private async Task ShowContactDetail(ResultadoBusqueda contact)
        {
            if (contact == null) return;

            var idSphUser = await _contactoDataService.ObtenerIdSphUserAsync(contact.IdUser);

            if (idSphUser.HasValue)
            {
                _windowService.ShowAddContactWindow(contact, idSphUser.Value);
            }
            else
            {
                MessageBox.Show("El contacto seleccionado no tiene un usuario de Sphere registrado y no se le pueden asignar contactos.", "Usuario no Válido", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        [RelayCommand]
        private async Task AddContact(ContactoAsignable contacto)
        {
            if (contacto == null) return;

            bool exito = await _contactoDataService.CambiarEstadoAsignacionAsync(_idSphUserPrincipal, contacto, 1);

            if (exito)
            {
                if (!ContactosAsignados.Any(c => c.IdUser == contacto.IdUser))
                {
                    ContactosAsignados.Add(contacto);
                }
            }
            else
            {
                MessageBox.Show("No se pudo asignar el contacto. Inténtelo de nuevo.");
            }
        }

        [RelayCommand]
        private async Task RemoveContact(ContactoAsignable contacto)
        {
            if (contacto == null) return;
            bool exito = await _contactoDataService.CambiarEstadoAsignacionAsync(_idSphUserPrincipal, contacto, 0);

            if (exito)
            {
                var contactoParaQuitar = ContactosAsignados.FirstOrDefault(c => c.IdUser == contacto.IdUser);
                if (contactoParaQuitar != null)
                {
                    ContactosAsignados.Remove(contactoParaQuitar);
                }
            }
            else
            {
                MessageBox.Show("No se pudo quitar el contacto. Inténtelo de nuevo.");
            }
        }

        #region Métodos OnChanged para carga en cascada y auto-filtrado

        async partial void OnSelectedDepartmentChanged(OpcionCombo value)
        {
            Areas.Clear();
            SubAreas.Clear();
            Cargos.Clear();
            SelectedArea = null;
            SelectedSubArea = null;
            SelectedCargo = null;

            if (value != null)
            {
                var areasList = await _filtroDataService.ObtenerAreasAsync(value.Id);
                Areas = new ObservableCollection<OpcionCombo>(areasList);
            }
            if (!_isClearingFilters) await Buscar();
        }

        async partial void OnSelectedAreaChanged(OpcionCombo value)
        {
            SubAreas.Clear();
            Cargos.Clear();
            SelectedSubArea = null;
            SelectedCargo = null;

            if (value != null)
            {
                var subAreasList = await _filtroDataService.ObtenerSubAreasAsync(value.Id);
                SubAreas = new ObservableCollection<OpcionCombo>(subAreasList);
            }
            if (!_isClearingFilters) await Buscar();
        }

        async partial void OnSelectedSubAreaChanged(OpcionCombo value)
        {
            Cargos.Clear();
            SelectedCargo = null;

            if (value != null)
            {
                var cargosList = await _filtroDataService.ObtenerCargosAsync(value.Id);
                Cargos = new ObservableCollection<OpcionCombo>(cargosList);
            }
            if (!_isClearingFilters) await Buscar();
        }
        async partial void OnSelectedCargoChanged(OpcionCombo value)
        {
            if (!_isClearingFilters) await Buscar();
        }

        async partial void OnSelectedAreaModalChanged(OpcionCombo value)
        {
            if (!_isClearingModalFilters)
            {
                await BuscarEnModal();
            }
        }

        [RelayCommand]
        private void CloseWindow(Window window)
        {
            if (window != null)
            {
                window.Close();
            }
        }
        #endregion
    }
}
