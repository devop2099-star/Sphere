using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using Sphere.Core.Interfaces.Services;
using Sphere.Core.Entities;

namespace Sphere.Services.Api
{
    public class WhatsAppService : IWhatsAppService
    {
        private string _myWhatsAppNumber;

        public event Action<MensajeModel> MensajeEntranteRecibido;
        public event Action<string, string> EstadoMensajeActualizado;

        private const string NodeServerUrl = "http://192.168.10.115:3000";
        private const int WpfListeningPort = 3001;

        private readonly HttpClient _httpClient = new();
        private IHost _webHost;
        private string _myUrl;


        private class EnvioResult { public string id { get; set; } }
        private class IncomingMessage { public string from { get; set; } public string body { get; set; } public string id { get; set; } public bool fromMe { get; set; } }
        private class StatusUpdate { public string id { get; set; } public string status { get; set; } }

        public void SetMyNumber(string myNumber)
        {
            _myWhatsAppNumber = myNumber;
        }

        public async Task IniciarServicioAsync()
        {
            StartWebServer();
            await RegisterWithServerAsync();
        }

        public async Task DetenerServicioAsync()
        {
            await UnregisterFromServerAsync();
            if (_webHost != null)
            {
                await _webHost.StopAsync();
            }
        }

        public async Task<bool> EnviarMensajeTextoAsync(ChatPreviewModel chat, string texto)
        {
            var payload = new { number = chat.Nombre, message = texto };
            var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync($"{NodeServerUrl}/api/whatsapp/send-message", content);
                if (!response.IsSuccessStatusCode) return false;

                var body = await response.Content.ReadAsStringAsync();

                var resultado = JsonConvert.DeserializeObject<EnvioResult>(body);

                if (resultado?.id != null)
                {
                    EstadoMensajeActualizado?.Invoke(resultado.id, "Enviado");
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error al enviar mensaje: {ex.Message}");
                return false;
            }
        }

        private void StartWebServer()
        {
            _webHost = Host.CreateDefaultBuilder()
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseUrls($"http://*:{WpfListeningPort}");
                    webBuilder.Configure(app =>
                    {
                        app.UseRouting();
                        app.UseEndpoints(endpoints =>
                        {
                            endpoints.MapPost("/api/whatsapp/receive-message", async ctx =>
                            {
                                try
                                {
                                    var inc = await ctx.Request.ReadFromJsonAsync<IncomingMessage>();

                                    var nuevoMensaje = new MensajeModel
                                    {
                                        ExternalId = inc.id,
                                        NumeroRemitente = inc.from,
                                        Content = inc.body,                        
                                        EsPropio = inc.fromMe,
                                        ContentTypeId = 1,              
                                        ContentTypeName = "Texto",           
                                        Hora = DateTime.Now
                                    };

                                    MensajeEntranteRecibido?.Invoke(nuevoMensaje);
                                    ctx.Response.StatusCode = 200;
                                }
                                catch (Exception ex) { Debug.WriteLine(ex.Message); ctx.Response.StatusCode = 400; }
                            });

                            endpoints.MapPost("/api/whatsapp/update-status", async ctx =>
                            {
                                try
                                {
                                    var statusUpdate = await ctx.Request.ReadFromJsonAsync<StatusUpdate>();
                                    if (statusUpdate != null && !string.IsNullOrEmpty(statusUpdate.id))
                                    {
                                        EstadoMensajeActualizado?.Invoke(statusUpdate.id, statusUpdate.status);
                                        Debug.WriteLine($"✅ Estado recibido para mensaje {statusUpdate.id}: {statusUpdate.status}");
                                    }
                                    ctx.Response.StatusCode = 200;
                                }
                                catch (Exception ex)
                                {
                                    Debug.WriteLine($"❌ Error procesando actualización de estado: {ex.Message}");
                                    ctx.Response.StatusCode = 400;
                                }
                            });
                        });
                    });
                }).Build();

            _webHost.Start();
        }

        private async Task RegisterWithServerAsync()
        {
            try
            {
                var localIp = GetLocalIPAddress();
                _myUrl = $"http://{localIp}:{WpfListeningPort}";
                var payload = new { url = _myUrl };
                var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                await _httpClient.PostAsync($"{NodeServerUrl}/api/clients/register", content);
                Debug.WriteLine($"✅ Servicio Registrado en el servidor con la URL: {_myUrl}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error al registrar servicio: {ex.Message}");
            }
        }

        private async Task UnregisterFromServerAsync()
        {
            if (string.IsNullOrEmpty(_myUrl)) return;
            try
            {
                var payload = new { url = _myUrl };
                var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                await _httpClient.PostAsync($"{NodeServerUrl}/api/clients/unregister", content);
                Debug.WriteLine($"➖ Registro de servicio cancelado en el servidor para la URL: {_myUrl}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error al cancelar registro de servicio: {ex.Message}");
            }
        }

        private string GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork) return ip.ToString();
            }
            throw new Exception("No se encontró IP local.");
        }
    }
}
