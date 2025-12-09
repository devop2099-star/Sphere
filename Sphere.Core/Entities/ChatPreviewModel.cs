using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace Sphere.Core.Entities
{
    public partial class ChatPreviewModel : ObservableObject
    {
        [ObservableProperty]
        private long _chatId;

        [ObservableProperty]
        private long _contactoId;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(NombreMostrado))]
        private string _nombre = "";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(NombreMostrado))]
        private string? _apodo;

        public string NombreMostrado => !string.IsNullOrEmpty(Apodo) ? Apodo : Nombre;

        [ObservableProperty]
        private string _ultimoMensaje = "";

        [ObservableProperty]
        private string _hora = "";

        [ObservableProperty]
        private string _imagenRuta = "";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TieneMensajesNoLeidos))]
        private int _cantidadNoLeidos;

        [ObservableProperty]
        private bool _estaExpandido;

        [ObservableProperty]
        private string _tipoChat = "Directo";

        [ObservableProperty]
        private bool _isSelected;

        [ObservableProperty]
        private bool _isPinned;

        [ObservableProperty]
        private bool _isArchived;

        [ObservableProperty]
        private UserStatus? _contactStatus;

        public ObservableCollection<MensajeModel> Mensajes { get; set; } = new();

        public bool TieneMensajesNoLeidos => CantidadNoLeidos > 0;

        public void ActualizarVistaPrevia(MensajeModel ultimoMensaje)
        {
            if (ultimoMensaje != null)
            {
                UltimoMensaje = ultimoMensaje.Content;
                Hora = ultimoMensaje.Hora.ToShortTimeString();
            }
        }
    }
}
