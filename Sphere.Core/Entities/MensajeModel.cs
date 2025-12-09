using CommunityToolkit.Mvvm.ComponentModel;

namespace Sphere.Core.Entities
{
    public partial class MensajeModel : ObservableObject
    {
        [ObservableProperty]
        private string? _content;

        [ObservableProperty]
        private long _contentTypeId;

        [ObservableProperty]
        private string _contentTypeName = "Texto";

        [ObservableProperty]
        private string? _serverPath;
        
        public string? ImageUrl => ServerPath != null ? $"https://192.168.10.115:10000/{ServerPath}" : null;

        public bool IsImage => ContentTypeId == 2;
        public bool IsFile => ContentTypeId == 5;
        public string? FileName => !string.IsNullOrEmpty(Content) ? Path.GetFileName(Content) : null;
        public string? FileSize { get; private set; }

        [ObservableProperty]
        private string _senderName;

        [ObservableProperty]
        private DateTime _hora;

        [ObservableProperty]
        private bool _esPropio;
        
        public string ParentChatType { get; set; }

        public bool IsGroupChat => !string.IsNullOrEmpty(ParentChatType) &&
                                   (ParentChatType.Equals("Grupo", StringComparison.OrdinalIgnoreCase) ||
                                    ParentChatType.Equals("Grupos", StringComparison.OrdinalIgnoreCase));

        [ObservableProperty]
        private string? _externalId;

        [ObservableProperty]
        private string? _numeroRemitente;

        public void SetFileDetails(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;
            var fileInfo = new FileInfo(filePath);
            Content = fileInfo.Name;
        }
    }
}
