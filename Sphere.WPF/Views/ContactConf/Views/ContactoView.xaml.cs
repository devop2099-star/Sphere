using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Sphere.WPF.Views.ContactConf.Views
{
    /// <summary>
    /// Lógica de interacción para ContactoView.xaml
    /// </summary>
    public partial class ContactoView : UserControl
    {
        public static readonly DependencyProperty ContactoClickCommandProperty =
            DependencyProperty.Register("ContactoClickCommand", typeof(ICommand), typeof(ContactoView), new PropertyMetadata(null));

        public ICommand ContactoClickCommand
        {
            get { return (ICommand)GetValue(ContactoClickCommandProperty); }
            set { SetValue(ContactoClickCommandProperty, value); }
        }
        public ContactoView()
        {
            InitializeComponent();
        }
        private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is ScrollViewer scrollViewer)
            {
                double offset = scrollViewer.HorizontalOffset - e.Delta;
                scrollViewer.ScrollToHorizontalOffset(offset);
                e.Handled = true;
            }
        }
    }
}
