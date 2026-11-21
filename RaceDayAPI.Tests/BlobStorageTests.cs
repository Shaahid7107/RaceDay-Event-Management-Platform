using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using RaceDayAPI.Services;
using Xunit;

namespace RaceDayAPI.Tests
{
    public class BlobStorageTests
    {
        [Fact]
        public async Task UploadImageAsync_ValidFile_ReturnsStoredBlobUrl()
        {
            var config = new ConfigurationBuilder().Build();
            var service = new BlobStorageService(config, null!);
            var bytes = Encoding.UTF8.GetBytes("fake-image-content");
            using var stream = new MemoryStream(bytes);
            IFormFile file = new FormFile(stream, 0, bytes.Length, "file", "banner.jpg")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/jpeg"
            };

            var url = await service.UploadImageAsync(file, "http://localhost:5037");
            Assert.NotNull(url);
            Assert.Contains("/blobs/", url);
            Assert.EndsWith(".jpg", url);
        }
    }
}
