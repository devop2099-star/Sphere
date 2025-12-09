using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Sphere.WPF.Views.GroupConf.Views
{
    public partial class InfoGroup : UserControl
    {
        public InfoGroup()
        {
            InitializeComponent();
        }
        public static readonly DependencyProperty CerrarCommandProperty =
               DependencyProperty.Register("CerrarCommand", typeof(ICommand), typeof(InfoGroup), new PropertyMetadata(null));

        public ICommand CerrarCommand
        {
            get { return (ICommand)GetValue(CerrarCommandProperty); }
            set { SetValue(CerrarCommandProperty, value); }
        }
    }
}
