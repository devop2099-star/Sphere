using CommunityToolkit.Mvvm.ComponentModel;

namespace Sphere.Core.Entities
{
    public partial class Contact : ObservableObject
    {
        [ObservableProperty]
        private long _idSphUser;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(NombreMostrado))]
        private string _nombre;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(NombreMostrado))]
        private string? _apodo;

        [ObservableProperty]
        private string _imagenRuta;

        [ObservableProperty]
        private bool _esFavorito;

        public string NombreMostrado => !string.IsNullOrEmpty(Apodo) ? Apodo : Nombre;
    }
}
