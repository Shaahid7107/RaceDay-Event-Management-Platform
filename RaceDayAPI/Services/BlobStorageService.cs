using System;
using System.IO;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace RaceDayAPI.Services
{
    public interface IBlobStorageService
    {
        Task<string> UploadImageAsync(IFormFile file, string baseUrl);
    }

    public class BlobStorageService : IBlobStorageService
    {
        private readonly string? _connectionString;
        private readonly string _containerName;
        private readonly string _localBlobFolder;

        public BlobStorageService(IConfiguration configuration, IWebHostEnvironment? env = null)
        {
            _connectionString = configuration["AzureBlobStorage:ConnectionString"];
            _containerName = configuration["AzureBlobStorage:ContainerName"] ?? "raceday-images";
            var webRoot = env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            _localBlobFolder = Path.Combine(webRoot, "blobs");
            Directory.CreateDirectory(_localBlobFolder);
        }

        public async Task<string> UploadImageAsync(IFormFile file, string baseUrl)
        {
            if (file == null || file.Length == 0)
                return string.Empty;

            var extension = Path.GetExtension(file.FileName);
            var safeName = $"{Guid.NewGuid():N}{extension}";

            if (!string.IsNullOrWhiteSpace(_connectionString) &&
                !_connectionString.Contains("YOUR_AZURE_CONNECTION_STRING"))
            {
                try
                {
                    var blobServiceClient = new BlobServiceClient(_connectionString);
                    var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);
                    await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

                    var blobClient = containerClient.GetBlobClient(safeName);
                    using var stream = file.OpenReadStream();
                    await blobClient.UploadAsync(stream, new BlobHttpHeaders { ContentType = file.ContentType });
                    return blobClient.Uri.ToString();
                }
                catch
                {
                    // Fallback to local API-hosted blob container if Azure cloud/emulator is unreachable
                }
            }

            var localFilePath = Path.Combine(_localBlobFolder, safeName);
            using (var fileStream = new FileStream(localFilePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return $"{baseUrl.TrimEnd('/')}/blobs/{safeName}";
        }
    }
}
