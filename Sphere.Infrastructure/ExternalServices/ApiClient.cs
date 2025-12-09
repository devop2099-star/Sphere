using Sphere.Core.Interfaces.Repositories;
using Sphere.Core.Entities; 
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text;

namespace Sphere.Infrastructure.ExternalServices
{
    public class ApiClient
    {
        private static readonly HttpClient client = new HttpClient();
        private static string _jwtToken = "";

        private readonly IContactRepository _contactRepository;

        static ApiClient()
        {
            client.BaseAddress = new Uri("https://localhost:7164/");
        }

        public ApiClient()
        {
            _contactRepository = null /* Inject via constructor */;
        }

        public async Task<bool> LoginAsync(string username, string password)
        {
            var loginData = new { Username = username, Password = password };
            var jsonContent = JsonSerializer.Serialize(loginData);
            var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            try
            {
                HttpResponseMessage response = await client.PostAsync("api/Auth/login", httpContent);

                if (response.IsSuccessStatusCode)
                {
                    string responseBody = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine("JSON Recibido de la API:");
                    Debug.WriteLine(responseBody);

                    using (JsonDocument jsonDoc = JsonDocument.Parse(responseBody))
                    {
                        JsonElement root = jsonDoc.RootElement;

                        if (root.TryGetProperty("token", out var tokenElement) &&
                            root.TryGetProperty("userId", out var userIdElement) &&
                            root.TryGetProperty("username", out var usernameElement) &&
                            tokenElement.GetString() is not null)
                        {
                            _jwtToken = tokenElement.GetString()!;

                            long apiUserId = userIdElement.GetInt32();
                            string user = usernameElement.GetString()!;

                            long? sphereUserId = await _contactRepository.ObtenerIdSphUserDesdeIdUserAsync(apiUserId);

                            if (!sphereUserId.HasValue)
                            {
                                Debug.WriteLine("Error de autenticación: El usuario no está configurado correctamente en Sphere.");
                                return false;
                            }

                            UserSession.StartSession(apiUserId, sphereUserId.Value, user);

                            Debug.WriteLine($"? Verificación de UserSession: ApiID='{UserSession.ApiUserId}', SphereID='{UserSession.SphereUserId}', Name='{UserSession.UserName}'");

                            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
                            return true;
                        }
                    }

                    Debug.WriteLine("Error: La respuesta del servidor no es válida o no tiene el formato esperado.");
                    return false;
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    Debug.WriteLine("Error: Credenciales inválidas.");
                    return false;
                }
                else
                {
                    Debug.WriteLine($"Error en el servidor: {response.StatusCode}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error de conexión con la API: {ex.Message}");
                return false;
            }
        }

        public void Logout()
        {
            _jwtToken = "";
            client.DefaultRequestHeaders.Authorization = null;
            UserSession.EndSession();
        }
    }
}

