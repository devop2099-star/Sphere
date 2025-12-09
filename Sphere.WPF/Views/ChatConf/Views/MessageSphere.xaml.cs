using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Sphere.WPF.Views.ChatConf.Views
{
    public partial class MessageSphere : UserControl
    {
        public static readonly DependencyProperty SelectionCommandProperty =
           DependencyProperty.Register("SelectionCommand", typeof(ICommand), typeof(MessageSphere), new PropertyMetadata(null));

        public ICommand SelectionCommand
        {
            get { return (ICommand)GetValue(SelectionCommandProperty); }
            set { SetValue(SelectionCommandProperty, value); }
        }

        public static readonly DependencyProperty ToggleExpandCommandProperty =
            DependencyProperty.Register("ToggleExpandCommand", typeof(ICommand), typeof(MessageSphere), new PropertyMetadata(null));

        public ICommand ToggleExpandCommand
        {
            get { return (ICommand)GetValue(ToggleExpandCommandProperty); }
            set { SetValue(ToggleExpandCommandProperty, value); }
        }
        public MessageSphere()
        {
            InitializeComponent();
        }
        private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is ScrollViewer scrollViewer)
            {
                scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset - e.Delta);
                e.Handled = true;
            }
        }
    }
}
