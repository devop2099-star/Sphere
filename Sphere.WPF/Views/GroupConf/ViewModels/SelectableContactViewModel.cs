using CommunityToolkit.Mvvm.ComponentModel;

namespace Sphere.WPF.Views.GroupConf.ViewModels
{
    public partial class SelectableContactViewModel : ObservableObject
    {
        public long ContactId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;

        [ObservableProperty]
        private bool _isSelected;

        public Action<SelectableContactViewModel>? OnSelectionChanged { get; set; }

        partial void OnIsSelectedChanged(bool value)
        {
            OnSelectionChanged?.Invoke(this);
        }
    }
}
