using CommunityToolkit.Mvvm.ComponentModel;

namespace Sphere.Core.Entities
{
    public partial class UserStatus : ObservableObject
    {
        [ObservableProperty]
        private long _idSttyp;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _colorHex = string.Empty;
    }
}
