using Sphere.Core.Interfaces.Repositories;
using Sphere.Infrastructure.Persistence.Repositories;
using Sphere.WPF.Views.ProfileConf.ViewModels;
using System.Windows;
using System.Windows.Input;
using Sphere.WPF.Views.WhatsappConf.Views;
using Sphere.WPF.Views.AsignarContact;

namespace Sphere.WPF.Views
{
    public partial class MainWindow : Window
    {
        private WhatsappConfig _whatsappConfigPage;
        private filterContact _filterContact;
        private readonly IContactRepository _contactRepository;
        public MainWindow()
        {
            InitializeComponent();
            _contactRepository = new ContactRepository();
            UserProfileMenuControl.DataContext = new UserProfileMenuViewModel(_contactRepository);
        }
        private void MainBorder_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                this.DragMove();
        }

        private void btnProfile_Click(object sender, RoutedEventArgs e)
        {
            ProfilePopup.IsOpen = !ProfilePopup.IsOpen;
        }

        private void Border_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }

        private void btnChat_Click(object sender, RoutedEventArgs e)
        {
            ContentPresenter.Content = new ChatSphere();
        }

        private void btnConfigWsp_Click(object sender, RoutedEventArgs e)
        {
            if (_whatsappConfigPage == null)
            {
                _whatsappConfigPage = new WhatsappConfig();
            }
            ContentPresenter.Content = _whatsappConfigPage;
        }

        private void btnAddContacts_Click(object sender, RoutedEventArgs e)
        {
            if (_filterContact == null)
            {
                _filterContact = new filterContact();
            }
            ContentPresenter.Content = _filterContact;
        }
    }
}
