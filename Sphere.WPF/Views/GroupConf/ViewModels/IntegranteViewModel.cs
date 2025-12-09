using CommunityToolkit.Mvvm.ComponentModel;
using Sphere.Core.Entities;

namespace Sphere.WPF.Views.GroupConf.ViewModels
{
    public partial class IntegranteViewModel : ObservableObject
    {
        [ObservableProperty]
        private long _contactId;

        [ObservableProperty]
        private string _nombre = string.Empty;

        [ObservableProperty]
        private string _imagenRuta = "pack://application:,,,/Resources/Images/default_user_avatar.png";

        [ObservableProperty]
        private string _rol = string.Empty;

        [ObservableProperty]
        private bool _esAdmin;

        [ObservableProperty]
        private UserStatus? _status;
        public bool EsUsuarioActual { get; set; }
    }
}
