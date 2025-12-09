using Sphere.Core.Interfaces.Repositories;
using Sphere.Core.Interfaces.Services;
using Sphere.Infrastructure.Persistence.Repositories;
using Sphere.Services.Api;
using Sphere.WPF.ViewModels;
using System.Windows;
using System.Windows.Controls;
using WpfApp = System.Windows.Application;

namespace Sphere.WPF.Views
{
    public partial class ChatSphere : UserControl
    {
        public MainChatViewModel ViewModel { get; }
        private bool isSearchMode = false;
        public ChatSphere()
        {
            InitializeComponent();
            IChatRepository chatRepository = new ChatRepository();
            IContactRepository contactRepository = new ContactRepository();
            IWhatsAppService whatsAppService = new WhatsAppService();
            IFileUploaderService fileUploaderService = new FileUploaderService();

            ViewModel = new MainChatViewModel(
                whatsAppService,
                WpfApp.Current.Dispatcher,
                chatRepository,
                contactRepository,
                fileUploaderService
            );

            DataContext = ViewModel;
            this.Loaded += ChatSphere_Loaded;
        }
        private async void ChatSphere_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainChatViewModel viewModel)
            {
                await viewModel.CargarDatosInicialesAsync();
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            isSearchMode = !isSearchMode;

            if (isSearchMode)
            {
                UserButton.Visibility = Visibility.Collapsed;
                ChatsLabel.Visibility = Visibility.Collapsed;
                SearchTextBox.Visibility = Visibility.Visible;
                SearchTextBox.Focus();
            }
            else
            {
                SearchTextBox.Visibility = Visibility.Collapsed;
                SearchTextBox.Text = string.Empty;
                UserButton.Visibility = Visibility.Visible;
                ChatsLabel.Visibility = Visibility.Visible;
            }
        }
    }
}
