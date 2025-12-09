namespace Sphere.Core.Interfaces.Services
{
    public interface IFileUploaderService
    {
        Task<string> UploadFileAsync(string localFilePath, string uploadFileName, string destinationFolder);
    }
}
