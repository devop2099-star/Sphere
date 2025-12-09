using System.Windows;
using System.Windows.Controls;
using WpfApp = System.Windows.Application;

namespace Sphere.WPF.Views.ProfileConf.Views
{
    public partial class UserProfileMenu : UserControl
    {
        public UserProfileMenu()
        {
            InitializeComponent();
        }
        private void CerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            var login = new Login.Login();
            login.Show();

            foreach (Window win in WpfApp.Current.Windows)
            {
                if (win != login)
                    win.Close();
            }
        }
    }
}
