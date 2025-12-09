using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sphere.Application.Services;
using System.Windows.Media.Imaging;
using WpfApp = System.Windows.Application;
using System.IO;


namespace Sphere.WPF.Views.WhatsappConf.ViewModels
{
    internal partial class WhatsappConfigViewModel : ObservableObject
    {
        private readonly SignalRService _signalRService;

        [ObservableProperty]
        private BitmapImage qrCodeImage;

        [ObservableProperty]
        private string connectionStatus = "Desconectado. Haz clic en Conectar.";

        public WhatsappConfigViewModel(SignalRService signalRService)
        {
            _signalRService = signalRService;
            _signalRService.QrCodeReceived += OnQrCodeReceived;
        }

        [RelayCommand]
        private async Task ConnectAsync()
        {
            ConnectionStatus = "Conectando...";
            // 'await' libera el hilo de la UI mientras se conecta
            await _signalRService.ConnectAsync();
            ConnectionStatus = "Conectado. Esperando QR del servidor...";
        }

        private void OnQrCodeReceived(string qrCodeBase64)
        {
            // Usamos InvokeAsync para evitar bloqueos del hilo de la UI
            _ = WpfApp.Current.Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    var bytes = Convert.FromBase64String(qrCodeBase64);
                    var image = new BitmapImage();
                    using (var stream = new MemoryStream(bytes))
                    {
                        stream.Position = 0;
                        image.BeginInit();
                        image.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
                        image.CacheOption = BitmapCacheOption.OnLoad;
                        image.UriSource = null;
                        image.StreamSource = stream;
                        image.EndInit();
                    }
                    image.Freeze(); // Buena práctica para rendimiento
                    QrCodeImage = image;
                    ConnectionStatus = "¡QR Recibido! Escanéalo con tu teléfono.";
                }
                catch (Exception ex)
                {
                    ConnectionStatus = $"Error al procesar el QR: {ex.Message}";
                    // Línea útil para ver el error completo en la ventana de Salida de VS
                    System.Diagnostics.Debug.WriteLine($"Error procesando QR: {ex}");
                }
            });
        }
    }
}
