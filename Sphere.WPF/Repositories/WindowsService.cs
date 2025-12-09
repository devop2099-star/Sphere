using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using Sphere.WPF.ViewModels;
using Sphere.WPF.Views.AsignarContact;
using System.Windows;
using System.Windows.Media.Effects;
using WpfApp = System.Windows.Application;

namespace Sphere.WPF.Repositories
{
    public class WindowsService : IWindowService
    {
        public void ShowAddContactWindow(ResultadoBusqueda contact, long idSphUser)
        {
            var mainWindow = WpfApp.Current.MainWindow;
            var blur = new BlurEffect { Radius = 7 };
            if (mainWindow != null)
            {
                mainWindow.Effect = blur;
            }

            var viewModelParaModal = new AddContactViewModel(contact, idSphUser);

            var modal = new AddContact
            {
                Owner = mainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                DataContext = viewModelParaModal
            };

            modal.ShowDialog();

            if (mainWindow != null)
            {
                mainWindow.Effect = null;
            }
        }
    }
}
