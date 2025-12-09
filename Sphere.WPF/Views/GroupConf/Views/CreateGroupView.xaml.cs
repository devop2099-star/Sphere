using System.Windows.Controls;
using System.Windows.Input;

namespace Sphere.WPF.Views.GroupConf.Views
{
    /// <summary>
    /// Lógica de interacción para CreateGroupView.xaml
    /// </summary>
    public partial class CreateGroupView : UserControl
    {
        public CreateGroupView()
        {
            InitializeComponent();
        }
        private void ParticipantsScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var scrollViewer = sender as ScrollViewer;
            if (scrollViewer == null) return;

            if (e.Delta < 0)
                scrollViewer.LineRight();
            else
                scrollViewer.LineLeft();

            e.Handled = true;
        }
    }
}
