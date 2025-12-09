using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sphere.Core.Entities;
using Sphere.Infrastructure.Persistence;
using System.Collections.ObjectModel;
using System.Windows;

namespace Sphere.WPF.ViewModels
{
    public partial class FilterContactViewModel : ObservableObject
    {
        private readonly FiltroDataService _dataService;

        [ObservableProperty] private ObservableCollection<OpcionCombo> _areas;
        [ObservableProperty] private OpcionCombo _selectedArea;
        [ObservableProperty] private string _textoBusquedaNombre;
        [ObservableProperty] private ObservableCollection<ResultadoBusqueda> _resultados;

        [ObservableProperty]
        private ObservableCollection<ResultadoBusqueda> _contactosAsignados;

        public FilterContactViewModel()
        {
            _dataService = new FiltroDataService();
            Resultados = new ObservableCollection<ResultadoBusqueda>();
            ContactosAsignados = new ObservableCollection<ResultadoBusqueda>();
            LoadInitialData();
        }

        private async void LoadInitialData()
        {
            var areasList = await _dataService.ObtenerAreasAsync(null);
            Areas = new ObservableCollection<OpcionCombo>(areasList);
        }

        [RelayCommand]
        private async Task Buscar()
        {
            var lista = await _dataService.BuscarContactosAsync(
                null,
                SelectedArea,
                null,
                null,
                TextoBusquedaNombre
            );
            Resultados = new ObservableCollection<ResultadoBusqueda>(lista);
        }

        [RelayCommand]
        private void Limpiar()
        {
            SelectedArea = null;
            TextoBusquedaNombre = string.Empty;
            Resultados.Clear();
        }

        [RelayCommand]
        private void AddContact(ResultadoBusqueda contacto)
        {
            if (contacto == null) return;

            if (!ContactosAsignados.Any(c => c.IdUser == contacto.IdUser))
            {
                ContactosAsignados.Add(contacto);
            }
            else
            {
                MessageBox.Show("Este contacto ya ha sido añadido.");
            }
        }

        [RelayCommand]
        private void RemoveContact(ResultadoBusqueda contacto)
        {
            if (contacto == null) return;
            ContactosAsignados.Remove(contacto);
        }

        [RelayCommand]
        private void AsignarContactos()
        {
            if (ContactosAsignados.Count == 0)
            {
                MessageBox.Show("No hay contactos para asignar.");
                return;
            }

            var nombres = string.Join(", ", ContactosAsignados.Select(c => c.NombreCompleto));
            MessageBox.Show($"Contactos asignados con éxito:\n{nombres}");

            ContactosAsignados.Clear();
        }
    }
}
