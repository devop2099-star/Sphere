using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Sphere.WPF.Views.ContactConf.Views
{
    public partial class InfoContact : UserControl
    {
        public static readonly DependencyProperty CerrarCommandProperty =
            DependencyProperty.Register("CerrarCommand", typeof(ICommand), typeof(InfoContact), new PropertyMetadata(null));

        public ICommand CerrarCommand
        {
            get { return (ICommand)GetValue(CerrarCommandProperty); }
            set { SetValue(CerrarCommandProperty, value); }
        }
        public InfoContact()
        {
            InitializeComponent();
        }
    }
}
