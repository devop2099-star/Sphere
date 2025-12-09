using CommunityToolkit.Mvvm.ComponentModel;

namespace Sphere.WPF.ViewModels
{
    public partial class SelectableContactViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool _isSelected;
        public long ContactId { get; set; }
        public string Name { get; set; }
        public string ImagePath { get; set; }
    }
}
