using CommunityToolkit.Mvvm.ComponentModel;

namespace Sphere.Core.Entities
{
    public partial class FiltroModel : ObservableObject
    {
        [ObservableProperty]
        private string _nombre;

        [ObservableProperty]
        private bool _isSelected;
    }
}
