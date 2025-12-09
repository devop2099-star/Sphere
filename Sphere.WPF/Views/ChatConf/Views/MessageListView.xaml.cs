using System.Windows.Controls;
using Sphere.WPF.Views.ChatConf.ViewModels;


namespace Sphere.WPF.Views.ChatConf.Views
{
    public partial class MessageListView : UserControl
    {
        public MessageListView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
        }
        private void OnDataContextChanged(object sender, System.Windows.DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is ChatDetailViewModel vm)
            {
                vm.MensajeAnadido = () => {
                    Dispatcher.InvokeAsync(() => {
                        if (MessagesListBox.Items.Count > 0)
                        {
                            var ultimoMensaje = MessagesListBox.Items[MessagesListBox.Items.Count - 1];
                            MessagesListBox.ScrollIntoView(ultimoMensaje);
                        }
                    }, System.Windows.Threading.DispatcherPriority.Background);
                };
            }
        }
    }
}
