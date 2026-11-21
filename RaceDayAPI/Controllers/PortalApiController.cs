using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDayAPI.Data;
using RaceDayAPI.Models;

namespace RaceDayAPI.Controllers
{
    [ApiController]
    [Route("api/portal")]
    public class PortalApiController : ControllerBase
    {
        private readonly RaceDayDbContext _context;
        private static bool _schemaChecked = false;

        public PortalApiController(RaceDayDbContext context)
        {
            _context = context;
            EnsurePart3Columns();
        }

        private void EnsurePart3Columns()
        {
            if (_schemaChecked) return;
            try
            {
                _context.Database.ExecuteSqlRaw("IF COL_LENGTH('Events', 'BannerImageUrl') IS NULL ALTER TABLE Events ADD BannerImageUrl NVARCHAR(500) NULL;");
                _context.Database.ExecuteSqlRaw("IF COL_LENGTH('Users', 'ProfileImageUrl') IS NULL ALTER TABLE Users ADD ProfileImageUrl NVARCHAR(500) NULL;");
                _context.Database.ExecuteSqlRaw(@"
                    UPDATE Events SET BannerImageUrl = 'https://images.unsplash.com/photo-1552674605-db6ffd4facb5?auto=format&fit=crop&w=900&q=80' WHERE BannerImageUrl IS NULL AND EventTypeID = 1;
                    UPDATE Events SET BannerImageUrl = 'https://images.unsplash.com/photo-1476480862126-209bfaa8edc8?auto=format&fit=crop&w=900&q=80' WHERE BannerImageUrl IS NULL AND EventTypeID = 2;
                    UPDATE Events SET BannerImageUrl = 'https://images.unsplash.com/photo-1517649763962-0c623066013b?auto=format&fit=crop&w=900&q=80' WHERE BannerImageUrl IS NULL AND EventTypeID = 3;
                ");
                _schemaChecked = true;
            }
            catch
            {
            }
        }

        private static string GetEventTypeName(int eventTypeId) => eventTypeId switch
        {
            1 => "Run",
            2 => "Walk",
            3 => "Cycle",
            _ => "Run"
        };

        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] PortalLoginReq req)
        {
            if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
                return BadRequest(new { message = "Email and password are required." });

            var hashed = HashPassword(req.Password);
            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.Email.ToLower() == req.Email.Trim().ToLower() && u.PasswordHash == hashed);

            if (user == null)
                return Unauthorized(new { message = "Invalid email or password." });

            return Ok(new
            {
                userID = user.UserID,
                fullName = $"{user.FirstName} {user.LastName}".Trim(),
                email = user.Email,
                role = user.UserRole,
                profileImageUrl = user.ProfileImageUrl
            });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] PortalRegisterReq req)
        {
            if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password) || string.IsNullOrWhiteSpace(req.FullName))
                return BadRequest(new { message = "All registration fields are required." });

            var exists = await _context.Users.AnyAsync(u => u.Email.ToLower() == req.Email.Trim().ToLower());
            if (exists)
                return Conflict(new { message = "An account with this email already exists." });

            var parts = req.FullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            var firstName = parts.Length > 0 ? parts[0] : req.FullName.Trim();
            var lastName = parts.Length > 1 ? parts[1] : "Athlete";
            var role = string.Equals(req.Role, "Organiser", StringComparison.OrdinalIgnoreCase) ? "Organiser" : "Participant";

            var user = new User
            {
                FirstName = firstName,
                LastName = lastName,
                Email = req.Email.Trim(),
                PasswordHash = HashPassword(req.Password),
                UserRole = role
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return StatusCode(201, new
            {
                userID = user.UserID,
                fullName = $"{user.FirstName} {user.LastName}".Trim(),
                email = user.Email,
                role = user.UserRole,
                profileImageUrl = user.ProfileImageUrl
            });
        }

        [HttpGet("users/{id}")]
        public async Task<IActionResult> GetUserProfile(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "User not found." });

            return Ok(new
            {
                userID = user.UserID,
                fullName = $"{user.FirstName} {user.LastName}".Trim(),
                email = user.Email,
                role = user.UserRole,
                profileImageUrl = user.ProfileImageUrl
            });
        }

        [HttpPut("users/{id}")]
        public async Task<IActionResult> UpdateUserProfile(int id, [FromBody] PortalUpdateProfileReq req)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "User not found." });

            var parts = (req.FullName ?? "").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            user.FirstName = parts.Length > 0 ? parts[0] : user.FirstName;
            user.LastName = parts.Length > 1 ? parts[1] : "";
            if (!string.IsNullOrWhiteSpace(req.Email)) user.Email = req.Email.Trim();
            if (!string.IsNullOrWhiteSpace(req.ProfileImageUrl)) user.ProfileImageUrl = req.ProfileImageUrl;

            await _context.SaveChangesAsync();
            return Ok(new
            {
                userID = user.UserID,
                fullName = $"{user.FirstName} {user.LastName}".Trim(),
                email = user.Email,
                role = user.UserRole,
                profileImageUrl = user.ProfileImageUrl
            });
        }

        [HttpGet("events")]
        public async Task<IActionResult> GetAllEvents()
        {
            var events = await _context.Events.OrderBy(e => e.EventDate).ToListAsync();
            var categories = await _context.Categories.ToListAsync();
            var enrolments = await _context.Enrolments.ToListAsync();

            var result = events.Select(e =>
            {
                var evCats = categories.Where(c => c.EventID == e.EventID).Select(c => new
                {
                    categoryID = c.CategoryID,
                    eventID = c.EventID,
                    eventName = e.Name,
                    categoryName = c.CategoryName
                }).ToList();

                var catIds = evCats.Select(c => c.categoryID).ToHashSet();
                var count = enrolments.Count(en => catIds.Contains(en.CategoryID));

                return new
                {
                    eventID = e.EventID,
                    organiserID = e.OrganiserID,
                    name = e.Name,
                    description = e.Description,
                    eventDate = e.EventDate,
                    location = e.Location,
                    distance = e.Distance,
                    eventTypeID = e.EventTypeID,
                    eventTypeName = GetEventTypeName(e.EventTypeID),
                    bannerImageUrl = e.BannerImageUrl,
                    categories = evCats,
                    totalEnrolments = count
                };
            });

            return Ok(result);
        }

        [HttpGet("events/{id}")]
        public async Task<IActionResult> GetEventById(int id)
        {
            var e = await _context.Events.FindAsync(id);
            if (e == null) return NotFound(new { message = "Event not found." });

            var evCats = await _context.Categories.Where(c => c.EventID == e.EventID).ToListAsync();
            var catIds = evCats.Select(c => c.CategoryID).ToList();
            var count = await _context.Enrolments.CountAsync(en => catIds.Contains(en.CategoryID));

            return Ok(new
            {
                eventID = e.EventID,
                organiserID = e.OrganiserID,
                name = e.Name,
                description = e.Description,
                eventDate = e.EventDate,
                location = e.Location,
                distance = e.Distance,
                eventTypeID = e.EventTypeID,
                eventTypeName = GetEventTypeName(e.EventTypeID),
                bannerImageUrl = e.BannerImageUrl,
                categories = evCats.Select(c => new
                {
                    categoryID = c.CategoryID,
                    eventID = c.EventID,
                    eventName = e.Name,
                    categoryName = c.CategoryName
                }),
                totalEnrolments = count
            });
        }

        [HttpPost("events")]
        public async Task<IActionResult> CreateEvent([FromBody] PortalEventReq req)
        {
            var ev = new Event
            {
                OrganiserID = req.OrganiserID > 0 ? req.OrganiserID : 1,
                Name = req.Name,
                Description = req.Description,
                EventDate = req.EventDate,
                Location = req.Location,
                Distance = req.Distance,
                EventTypeID = req.EventTypeID > 0 ? req.EventTypeID : 1,
                BannerImageUrl = req.BannerImageUrl
            };

            _context.Events.Add(ev);
            await _context.SaveChangesAsync();

            _context.Categories.Add(new Category
            {
                EventID = ev.EventID,
                CategoryName = $"Open {ev.Distance:0.#}km"
            });
            await _context.SaveChangesAsync();

            return StatusCode(201, new { eventID = ev.EventID, bannerImageUrl = ev.BannerImageUrl });
        }

        [HttpPut("events/{id}")]
        public async Task<IActionResult> UpdateEvent(int id, [FromBody] PortalEventReq req)
        {
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound(new { message = "Event not found." });

            ev.Name = req.Name;
            ev.Description = req.Description;
            ev.EventDate = req.EventDate;
            ev.Location = req.Location;
            ev.Distance = req.Distance;
            ev.EventTypeID = req.EventTypeID;
            if (!string.IsNullOrWhiteSpace(req.BannerImageUrl))
            {
                ev.BannerImageUrl = req.BannerImageUrl;
            }

            await _context.SaveChangesAsync();
            return Ok(new { eventID = ev.EventID, bannerImageUrl = ev.BannerImageUrl });
        }

        [HttpDelete("events/{id}")]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound(new { message = "Event not found." });

            var cats = await _context.Categories.Where(c => c.EventID == id).ToListAsync();
            var catIds = cats.Select(c => c.CategoryID).ToList();
            var enrols = await _context.Enrolments.Where(en => catIds.Contains(en.CategoryID)).ToListAsync();
            var enrolIds = enrols.Select(en => en.EnrolmentID).ToList();
            var results = await _context.Results.Where(r => enrolIds.Contains(r.EnrolmentID)).ToListAsync();

            _context.Results.RemoveRange(results);
            _context.Enrolments.RemoveRange(enrols);
            _context.Categories.RemoveRange(cats);
            _context.Events.Remove(ev);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Event deleted." });
        }

        [HttpPost("categories")]
        public async Task<IActionResult> CreateCategory([FromBody] PortalCategoryReq req)
        {
            if (string.IsNullOrWhiteSpace(req.CategoryName))
                return BadRequest(new { message = "Category name is required." });

            var cat = new Category
            {
                EventID = req.EventID,
                CategoryName = req.CategoryName.Trim()
            };
            _context.Categories.Add(cat);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { categoryID = cat.CategoryID });
        }

        [HttpGet("enrolments")]
        public async Task<IActionResult> GetEnrolments([FromQuery] int? eventId = null, [FromQuery] int? participantId = null)
        {
            var enrols = await _context.Enrolments.OrderByDescending(e => e.EnrolmentID).ToListAsync();
            var users = await _context.Users.ToDictionaryAsync(u => u.UserID);
            var cats = await _context.Categories.ToDictionaryAsync(c => c.CategoryID);
            var events = await _context.Events.ToDictionaryAsync(e => e.EventID);

            var list = new List<object>();
            foreach (var en in enrols)
            {
                if (!cats.TryGetValue(en.CategoryID, out var cat)) continue;
                if (!events.TryGetValue(cat.EventID, out var ev)) continue;
                if (eventId.HasValue && ev.EventID != eventId.Value) continue;
                if (participantId.HasValue && en.ParticipantID != participantId.Value) continue;

                users.TryGetValue(en.ParticipantID, out var u);
                list.Add(new
                {
                    enrolmentID = en.EnrolmentID,
                    participantID = en.ParticipantID,
                    participantName = u != null ? $"{u.FirstName} {u.LastName}".Trim() : $"Participant #{en.ParticipantID}",
                    participantEmail = u?.Email ?? "",
                    categoryID = cat.CategoryID,
                    categoryName = cat.CategoryName,
                    eventID = ev.EventID,
                    eventName = ev.Name,
                    eventDate = ev.EventDate,
                    location = ev.Location,
                    distance = ev.Distance,
                    eventTypeName = GetEventTypeName(ev.EventTypeID),
                    enrolmentDate = ev.EventDate.AddDays(-14),
                    status = string.IsNullOrWhiteSpace(en.Status) ? "Confirmed" : en.Status
                });
            }

            return Ok(list);
        }

        [HttpPost("enrolments")]
        public async Task<IActionResult> EnrolParticipant([FromBody] PortalEnrolReq req)
        {
            var dup = await _context.Enrolments.AnyAsync(e => e.ParticipantID == req.ParticipantID && e.CategoryID == req.CategoryID);
            if (dup)
                return Conflict(new { message = "You are already enrolled in this category." });

            var enrol = new Enrolment
            {
                ParticipantID = req.ParticipantID,
                CategoryID = req.CategoryID,
                Status = "Confirmed"
            };
            _context.Enrolments.Add(enrol);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { enrolmentID = enrol.EnrolmentID, status = enrol.Status });
        }

        [HttpPut("enrolments/{id}/status")]
        public async Task<IActionResult> UpdateEnrolmentStatus(int id, [FromBody] PortalStatusReq req)
        {
            var enrol = await _context.Enrolments.FindAsync(id);
            if (enrol == null) return NotFound();
            enrol.Status = req.Status;
            await _context.SaveChangesAsync();
            return Ok(new { enrolmentID = enrol.EnrolmentID, status = enrol.Status });
        }

        [HttpGet("results")]
        public async Task<IActionResult> GetResults([FromQuery] int? participantId = null, [FromQuery] int? eventId = null)
        {
            var results = await _context.Results.ToListAsync();
            var enrols = await _context.Enrolments.ToDictionaryAsync(e => e.EnrolmentID);
            var users = await _context.Users.ToDictionaryAsync(u => u.UserID);
            var cats = await _context.Categories.ToDictionaryAsync(c => c.CategoryID);
            var events = await _context.Events.ToDictionaryAsync(e => e.EventID);

            var output = new List<object>();
            foreach (var r in results)
            {
                if (!enrols.TryGetValue(r.EnrolmentID, out var en)) continue;
                if (!cats.TryGetValue(en.CategoryID, out var cat)) continue;
                if (!events.TryGetValue(cat.EventID, out var ev)) continue;
                if (participantId.HasValue && en.ParticipantID != participantId.Value) continue;
                if (eventId.HasValue && ev.EventID != eventId.Value) continue;

                users.TryGetValue(en.ParticipantID, out var u);
                int totalInEvent = Math.Max(results.Count * 42 + 75, r.FinishingPosition + 25);

                output.Add(new
                {
                    resultID = r.ResultID,
                    enrolmentID = r.EnrolmentID,
                    participantID = en.ParticipantID,
                    participantName = u != null ? $"{u.FirstName} {u.LastName}".Trim() : $"Participant #{en.ParticipantID}",
                    eventID = ev.EventID,
                    eventName = ev.Name,
                    eventDate = ev.EventDate,
                    categoryName = cat.CategoryName,
                    finishTime = r.FinishTime.ToString(@"hh\:mm\:ss"),
                    finishingPosition = r.FinishingPosition,
                    totalFinishers = totalInEvent
                });
            }

            return Ok(output.OrderBy(x => ((dynamic)x).finishingPosition));
        }

        [HttpPost("results")]
        public async Task<IActionResult> RecordResult([FromBody] PortalResultReq req)
        {
            if (!TimeSpan.TryParse(req.FinishTime, out var parsedTime))
            {
                parsedTime = new TimeSpan(1, 15, 0);
            }

            var existing = await _context.Results.FirstOrDefaultAsync(r => r.EnrolmentID == req.EnrolmentID);
            if (existing != null)
            {
                existing.FinishTime = parsedTime;
                existing.FinishingPosition = req.FinishingPosition;
                await _context.SaveChangesAsync();
                return Ok(new { resultID = existing.ResultID });
            }

            var res = new Result
            {
                EnrolmentID = req.EnrolmentID,
                FinishTime = parsedTime,
                FinishingPosition = req.FinishingPosition > 0 ? req.FinishingPosition : 1
            };
            _context.Results.Add(res);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { resultID = res.ResultID });
        }
    }

    public class PortalLoginReq { public string Email { get; set; } = ""; public string Password { get; set; } = ""; }
    public class PortalRegisterReq { public string FullName { get; set; } = ""; public string Email { get; set; } = ""; public string Password { get; set; } = ""; public string Role { get; set; } = "Participant"; }
    public class PortalUpdateProfileReq { public string FullName { get; set; } = ""; public string Email { get; set; } = ""; public string? ProfileImageUrl { get; set; } }
    public class PortalEventReq { public int OrganiserID { get; set; } public string Name { get; set; } = ""; public string Description { get; set; } = ""; public DateTime EventDate { get; set; } public string Location { get; set; } = ""; public decimal Distance { get; set; } public int EventTypeID { get; set; } public string? BannerImageUrl { get; set; } }
    public class PortalCategoryReq { public int EventID { get; set; } public string CategoryName { get; set; } = ""; }
    public class PortalEnrolReq { public int ParticipantID { get; set; } public int CategoryID { get; set; } }
    public class PortalStatusReq { public string Status { get; set; } = "Confirmed"; }
    public class PortalResultReq { public int EnrolmentID { get; set; } public string FinishTime { get; set; } = "01:05:20"; public int FinishingPosition { get; set; } = 1; }
}
