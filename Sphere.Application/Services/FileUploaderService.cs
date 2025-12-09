using System.Diagnostics;
using Sphere.Core.Interfaces.Services;
using System.Web;

public class FileUploaderService : IFileUploaderService
{
    private readonly HttpClient _httpClient;
    private const string ServerBaseUrl = "https://192.168.10.115:10000/";

    public FileUploaderService()
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        };

        _httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(ServerBaseUrl)
        };
    }

    public async Task<string> UploadFileAsync(string localFilePath, string uploadFileName, string destinationFolder)
    {
        string serverPath = $"/home/wjs/whatsapp-bot/{destinationFolder}";
        string encodedPath = HttpUtility.UrlEncode(serverPath);
        string uploadId = DateTime.Now.Ticks.ToString();
        string requestUri = $"filemin/upload.cgi?path={encodedPath}&id={uploadId}";

        Debug.WriteLine($"Enviando archivo a: {requestUri}");

        try
        {
            using var form = new MultipartFormDataContent();
            using var fileStream = File.OpenRead(localFilePath);
            using var streamContent = new StreamContent(fileStream);

            form.Add(streamContent, "upload", uploadFileName);

            HttpResponseMessage response = await _httpClient.PostAsync(requestUri, form);

            if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Redirect)
            {
                string relativeServerPath = $"{destinationFolder}/{uploadFileName}";
                Debug.WriteLine($"¡ÉXITO! Archivo subido. Ruta guardada: {relativeServerPath}");
                return relativeServerPath;
            }
            else
            {
                string errorContent = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"Error al subir archivo: {response.StatusCode}. Respuesta: {errorContent}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Excepción al subir archivo: {ex.Message}");
            return null;
        }
    }
}
