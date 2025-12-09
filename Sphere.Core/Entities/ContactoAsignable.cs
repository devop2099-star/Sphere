using CommunityToolkit.Mvvm.ComponentModel;

namespace Sphere.Core.Entities
{
    public partial class ContactoAsignable : ObservableObject
    {
        public int IdUser { get; set; }
        public string NombreCompleto { get; set; }
        public string NombreArea { get; set; }
        public long? IdSphUser { get; set; }

        [ObservableProperty]
        private bool _isAssigned;
    }
}
