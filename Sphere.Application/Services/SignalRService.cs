using Microsoft.AspNetCore.SignalR.Client;

namespace Sphere.Application.Services
{
    public class SignalRService
    {
        private HubConnection _hubConnection;

        // Evento que se disparará cuando recibamos un QR
        public event Action<string> QrCodeReceived;

        public async Task ConnectAsync()
        {
            // Construye la conexión apuntando a tu servidor
            _hubConnection = new HubConnectionBuilder()
                .WithUrl("http://192.168.10.243/chatHub") // <-- ¡CAMBIA ESTO!
                .Build();

            // --- Define qué hacer cuando el servidor te llama ---
            // El servidor llamará a "ReceiveQrCodeBase64" y nos pasará el string del QR
            _hubConnection.On<string>("ReceiveQrCodeBase64", (qrCodeBase64) =>
            {
                // Cuando recibimos el QR, disparamos nuestro evento
                QrCodeReceived?.Invoke(qrCodeBase64);
            });

            // (Aquí definirías otros eventos como "ReceiveWhatsAppMessage", etc.)

            try
            {
                await _hubConnection.StartAsync();
                Console.WriteLine("Conexión con SignalR establecida.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al conectar con SignalR: {ex.Message}");
            }
        }
    }
}

