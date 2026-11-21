using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RaceDayMVC.Models;
using RaceDayMVC.Services;

namespace RaceDayMVC.Controllers
{
    public class ParticipantController : Controller
    {
        private readonly RaceDayApiClient _api;

        public ParticipantController(RaceDayApiClient api)
        {
            _api = api;
        }

        private bool IsAuthorisedParticipant()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return string.Equals(role, "Participant", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<IActionResult> Index(string? search = null, string? eventType = null)
        {
            if (!IsAuthorisedParticipant()) return RedirectToAction("Login", "Account");

            var events = await _api.GetEventsAsync();
            if (!string.IsNullOrWhiteSpace(search))
            {
                events = events.Where(e =>
                    e.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    e.Location.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    e.Description.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            if (!string.IsNullOrWhiteSpace(eventType) && eventType != "All")
            {
                events = events.Where(e => string.Equals(e.EventTypeName, eventType, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            ViewBag.Search = search;
            ViewBag.EventType = eventType ?? "All";
            return View(events);
        }

        public async Task<IActionResult> EventDetails(int id)
        {
            if (!IsAuthorisedParticipant()) return RedirectToAction("Login", "Account");
            var ev = await _api.GetEventByIdAsync(id);
            if (ev == null) return RedirectToAction("Index");
            return View(ev);
        }

        [HttpPost]
        public async Task<IActionResult> EnterEvent(int eventId, int categoryId)
        {
            if (!IsAuthorisedParticipant()) return RedirectToAction("Login", "Account");
            var userId = HttpContext.Session.GetInt32("UserID") ?? 3;

            var (success, message) = await _api.EnrolInEventAsync(userId, categoryId);
            TempData[success ? "Success" : "Error"] = message;
            return success ? RedirectToAction("MyEnrolments") : RedirectToAction("EventDetails", new { id = eventId });
        }

        public async Task<IActionResult> MyEnrolments()
        {
            if (!IsAuthorisedParticipant()) return RedirectToAction("Login", "Account");
            var userId = HttpContext.Session.GetInt32("UserID") ?? 3;
            var enrolments = await _api.GetEnrolmentsAsync(participantId: userId);
            return View(enrolments);
        }

        public async Task<IActionResult> MyResults()
        {
            if (!IsAuthorisedParticipant()) return RedirectToAction("Login", "Account");
            var userId = HttpContext.Session.GetInt32("UserID") ?? 3;
            var results = await _api.GetResultsAsync(participantId: userId);
            return View(results);
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!IsAuthorisedParticipant()) return RedirectToAction("Login", "Account");
            var userId = HttpContext.Session.GetInt32("UserID") ?? 3;
            var profile = await _api.GetUserProfileAsync(userId) ?? new UserProfileViewModel
            {
                UserID = userId,
                FullName = HttpContext.Session.GetString("UserName") ?? "Alice Participant",
                Email = HttpContext.Session.GetString("UserEmail") ?? "alice@gmail.com",
                Role = "Participant"
            };
            return View(profile);
        }

        [HttpPost]
        public async Task<IActionResult> Profile(UserProfileViewModel model)
        {
            if (!IsAuthorisedParticipant()) return RedirectToAction("Login", "Account");
            var userId = HttpContext.Session.GetInt32("UserID") ?? 3;
            model.UserID = userId;

            if (model.ProfilePictureFile != null && model.ProfilePictureFile.Length > 0)
            {
                var uploadedUrl = await _api.UploadFileThroughApiAsync(model.ProfilePictureFile, userId: userId);
                if (!string.IsNullOrEmpty(uploadedUrl))
                {
                    model.ProfileImageUrl = uploadedUrl;
                    HttpContext.Session.SetString("ProfileImageUrl", uploadedUrl);
                }
            }

            await _api.UpdateUserProfileAsync(model);
            HttpContext.Session.SetString("UserName", model.FullName);
            HttpContext.Session.SetString("UserEmail", model.Email);

            TempData["Success"] = "Profile information and profile picture saved via Azure Blob Storage!";
            return RedirectToAction("Profile");
        }
    }
}
