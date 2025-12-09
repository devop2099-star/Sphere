using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Win32;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using Sphere.Core.Interfaces.Services;
using Sphere.WPF.Messages;
using Sphere.WPF.ViewModels;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Sphere.WPF.Views.EmojiConf.ViewModels;
using System.IO;

namespace Sphere.WPF.Views.ChatConf.ViewModels
{
    public partial class ChatDetailViewModel : ObservableObject
    {
        private readonly IWhatsAppService _whatsAppService;
        private readonly IChatRepository _chatRepository;
        private readonly IFileUploaderService _fileUploaderService;
        private readonly MainChatViewModel _mainViewModel;

        public ChatPreviewModel Chat { get; }

        public Action? MensajeAnadido;
        public EmojiPickerViewModel EmojiPickerViewModel { get; }

        [ObservableProperty]
        private bool _isEmojiPickerVisible;

        public string ImagenRuta => Chat.ImagenRuta;
        public ObservableCollection<MensajeModel> Mensajes => Chat.Mensajes;

        [ObservableProperty]
        private string _nuevoMensaje;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EnviarMensajeCommand))]
        private bool _hayTextoParaEnviar;

        [ObservableProperty]
        private bool _isAttachMenuOpen;


        partial void OnNuevoMensajeChanged(string value)
        {
            HayTextoParaEnviar = !string.IsNullOrWhiteSpace(value);

        }
        public ChatDetailViewModel(ChatPreviewModel chat, IWhatsAppService whatsAppService, IChatRepository chatRepository, IFileUploaderService fileUploaderService, MainChatViewModel mainViewModel)
        {
            Chat = chat;
            _whatsAppService = whatsAppService;
            _chatRepository = chatRepository;
            _fileUploaderService = fileUploaderService;
            _mainViewModel = mainViewModel;
            _nuevoMensaje = string.Empty;

            EmojiPickerViewModel = new EmojiPickerViewModel();

            EmojiPickerViewModel.EmojiSeleccionado += (emojiCharacter) =>
            {
                NuevoMensaje += emojiCharacter;
            };
        }

        [RelayCommand]
        private void AbrirSelectorEmoji()
        {
            IsEmojiPickerVisible = !IsEmojiPickerVisible;

            Debug.WriteLine($"Emoji Picker abierto: {IsEmojiPickerVisible}");

            if (EmojiPickerViewModel != null)
            {
                Debug.WriteLine($"EmojiPickerViewModel tiene {EmojiPickerViewModel.Emojis.Count} emojis cargados.");

            }
            else
            {
                Debug.WriteLine("EmojiPickerViewModel es NULL.");
            }
        }

        [RelayCommand]
        private async void EnviarMensaje()
        {
            if (string.IsNullOrWhiteSpace(NuevoMensaje)) return;

            bool isNewChat = this.Chat.ChatId == 0;

            var mensajeAEnviar = NuevoMensaje;
            var nuevoMensaje = new MensajeModel
            {
                Content = mensajeAEnviar,
                EsPropio = true,
                Hora = DateTime.Now,
                ContentTypeId = 1,
                ContentTypeName = "Texto"
            };

            Mensajes.Add(nuevoMensaje);
            Chat.ActualizarVistaPrevia(nuevoMensaje);
            _mainViewModel.NotificarMensajeEnviado(this.Chat);
            NuevoMensaje = string.Empty;
            MensajeAnadido?.Invoke();

            await _chatRepository.AsegurarChatYGuardarMensajeAsync(this.Chat, nuevoMensaje, creadoPorMi: true);

            if (isNewChat && this.Chat.ChatId != 0)
            {
                WeakReferenceMessenger.Default.Send(new ChatMadeOfficialMessage(this.Chat));
            }

            if (Chat.TipoChat == "WhatsApp")
            {
                await _whatsAppService.EnviarMensajeTextoAsync(Chat, mensajeAEnviar);
            }
        }

        private bool PuedeEnviarMensaje()
        {
            return HayTextoParaEnviar;
        }


        [RelayCommand]
        private void AbrirMenuAdjuntar()
        {
            IsAttachMenuOpen = !IsAttachMenuOpen;
        }
        [RelayCommand]
        private async void SubirImagen()
        {
            var dialog = new OpenFileDialog { Filter = "Archivos de Imagen|*.jpg;*.jpeg;*.png;*.gif" };
            if (dialog.ShowDialog() != true) return;

            string nuevoNombreUnico = $"{Guid.NewGuid()}{Path.GetExtension(dialog.FileName)}";

            string rutaEnServidor = await _fileUploaderService.UploadFileAsync(dialog.FileName, nuevoNombreUnico, "img_sphere");

            if (string.IsNullOrEmpty(rutaEnServidor))
            {
                Debug.WriteLine("La subida del archivo al servidor falló. No se guardará en la base de datos.");
                return;
            }

            var nuevoMensaje = new MensajeModel
            {
                EsPropio = true,
                Hora = DateTime.Now,
                ContentTypeId = 2,
                ContentTypeName = "Imagen",
                ServerPath = rutaEnServidor
            };
            nuevoMensaje.SetFileDetails(dialog.FileName);

            Mensajes.Add(nuevoMensaje);
            Chat.ActualizarVistaPrevia(nuevoMensaje);
            _mainViewModel.NotificarMensajeEnviado(this.Chat);
            IsAttachMenuOpen = false;

            await _chatRepository.GuardarMensajeDeArchivoAsync(this.Chat, nuevoMensaje, rutaEnServidor);
        }

        [RelayCommand]
        private async void SubirArchivo()
        {
            var dialog = new OpenFileDialog { Filter = "Todos los archivos|*.*" };
            if (dialog.ShowDialog() != true) return;

            string nuevoNombreUnico = $"{Guid.NewGuid()}{Path.GetExtension(dialog.FileName)}";
            string rutaEnServidor = await _fileUploaderService.UploadFileAsync(dialog.FileName, nuevoNombreUnico, "file_sphere");

            if (string.IsNullOrEmpty(rutaEnServidor))
            {
                Debug.WriteLine("La subida del archivo falló.");
                return;
            }

            var nuevoMensaje = new MensajeModel
            {
                EsPropio = true,
                Hora = DateTime.Now,
                ContentTypeId = 5,
                ContentTypeName = "Documento",
                ServerPath = rutaEnServidor
            };
            nuevoMensaje.SetFileDetails(dialog.FileName);

            Mensajes.Add(nuevoMensaje);
            Chat.ActualizarVistaPrevia(nuevoMensaje);
            _mainViewModel.NotificarMensajeEnviado(this.Chat);
            IsAttachMenuOpen = false;

            await _chatRepository.GuardarMensajeDeArchivoAsync(this.Chat, nuevoMensaje, rutaEnServidor);
        }

        private string FormatearPesoArchivo(long bytes)
        {
            string[] sufijos = { "B", "KB", "MB", "GB", "TB" };
            int i = 0;
            double dblSByte = bytes;
            if (bytes > 1024)
            {
                for (i = 0; (bytes / 1024) > 0; i++, bytes /= 1024)
                {
                    dblSByte = bytes / 1024.0;
                }
            }
            return $"{dblSByte:0.##} {sufijos[i]}";
        }

        [RelayCommand]
        private void AccionMensaje(MensajeModel? mensaje)
        {
            if (mensaje == null) return;

            switch (mensaje.ContentTypeName?.ToLower())
            {
                case "imagen":
                    if (!string.IsNullOrEmpty(mensaje.Content))
                    {
                        WeakReferenceMessenger.Default.Send(new OpenImage(mensaje.Content));
                    }
                    break;
                case "documento":
                    DescargarArchivo(mensaje);
                    break;
            }
        }

        private void DescargarArchivo(MensajeModel mensaje)
        {
            if (string.IsNullOrEmpty(mensaje.Content) || !File.Exists(mensaje.Content))
            {
                Debug.WriteLine("Error: La ruta del archivo original no es válida o no se encontró.");
                return;
            }
            var dialog = new SaveFileDialog
            {
                FileName = mensaje.FileName,
                Title = "Guardar archivo",
                Filter = $"Archivo ({Path.GetExtension(mensaje.FileName)})|*{Path.GetExtension(mensaje.FileName)}|Todos los archivos|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    File.Copy(mensaje.Content, dialog.FileName, true);
                    Debug.WriteLine($"Archivo real copiado en: {dialog.FileName}");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error al guardar el archivo: {ex.Message}");
                }
            }
        }
    }
}
