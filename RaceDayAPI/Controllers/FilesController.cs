using Microsoft.AspNetCore.Mvc;
using RaceDayAPI.Data;
using RaceDayAPI.Services;

namespace RaceDayAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FilesController : ControllerBase
    {
        private readonly IBlobStorageService _blobStorageService;
        private readonly RaceDayDbContext _context;

        public FilesController(IBlobStorageService blobStorageService, RaceDayDbContext context)
        {
            _blobStorageService = blobStorageService;
            _context = context;
        }

        /// <summary>
        /// Uploads an event banner image or participant profile picture to Azure Blob Storage via the API.
        /// </summary>
        [HttpPost("upload")]
        public async Task<IActionResult> Upload(IFormFile file, [FromQuery] int? eventId = null, [FromQuery] int? userId = null)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Please select a valid image file to upload." });

            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var blobUrl = await _blobStorageService.UploadImageAsync(file, baseUrl);

            if (eventId.HasValue)
            {
                var ev = await _context.Events.FindAsync(eventId.Value);
                if (ev != null)
                {
                    ev.BannerImageUrl = blobUrl;
                    await _context.SaveChangesAsync();
                }
            }

            if (userId.HasValue)
            {
                var user = await _context.Users.FindAsync(userId.Value);
                if (user != null)
                {
                    user.ProfileImageUrl = blobUrl;
                    await _context.SaveChangesAsync();
                }
            }

            return Ok(new { url = blobUrl, message = "Image uploaded and stored in Blob Storage successfully." });
        }
    }
}
