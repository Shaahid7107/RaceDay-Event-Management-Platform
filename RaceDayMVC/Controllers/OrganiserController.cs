using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RaceDayMVC.Models;
using RaceDayMVC.Services;

namespace RaceDayMVC.Controllers
{
    public class OrganiserController : Controller
    {
        private readonly RaceDayApiClient _api;

        public OrganiserController(RaceDayApiClient api)
        {
            _api = api;
        }

        private bool IsAuthorisedOrganiser()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return string.Equals(role, "Organiser", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");

            var events = await _api.GetEventsAsync();
            var enrolments = await _api.GetEnrolmentsAsync();
            ViewBag.TotalEvents = events.Count;
            ViewBag.TotalEnrolments = enrolments.Count;
            ViewBag.UpcomingCount = events.Count(e => e.EventDate >= DateTime.Today);
            return View(events);
        }

        public async Task<IActionResult> Events()
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            var events = await _api.GetEventsAsync();
            return View(events);
        }

        [HttpGet]
        public IActionResult CreateEvent()
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            return View(new EventFormViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> CreateEvent(EventFormViewModel model)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            if (!ModelState.IsValid) return View(model);

            var organiserId = HttpContext.Session.GetInt32("UserID") ?? 1;
            string? bannerUrl = null;
            if (model.BannerImageFile != null && model.BannerImageFile.Length > 0)
            {
                bannerUrl = await _api.UploadFileThroughApiAsync(model.BannerImageFile);
            }

            var newId = await _api.CreateEventAsync(model, organiserId, bannerUrl);
            if (newId.HasValue)
            {
                TempData["Success"] = "Race event created and banner stored in Azure Blob Storage via API!";
                return RedirectToAction("Events");
            }

            TempData["Error"] = "Could not create event. Please check your inputs.";
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditEvent(int id)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            var ev = await _api.GetEventByIdAsync(id);
            if (ev == null) return RedirectToAction("Events");

            return View(new EventFormViewModel
            {
                EventID = ev.EventID,
                Name = ev.Name,
                Description = ev.Description,
                EventDate = ev.EventDate,
                Location = ev.Location,
                Distance = ev.Distance,
                EventTypeID = ev.EventTypeID,
                ExistingBannerUrl = ev.BannerImageUrl
            });
        }

        [HttpPost]
        public async Task<IActionResult> EditEvent(EventFormViewModel model)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            if (!ModelState.IsValid) return View(model);

            string? bannerUrl = model.ExistingBannerUrl;
            if (model.BannerImageFile != null && model.BannerImageFile.Length > 0)
            {
                var uploaded = await _api.UploadFileThroughApiAsync(model.BannerImageFile, eventId: model.EventID);
                if (!string.IsNullOrEmpty(uploaded)) bannerUrl = uploaded;
            }

            await _api.UpdateEventAsync(model, bannerUrl);
            TempData["Success"] = "Event details and banner updated successfully!";
            return RedirectToAction("Events");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            await _api.DeleteEventAsync(id);
            TempData["Success"] = "Event removed.";
            return RedirectToAction("Events");
        }

        [HttpGet]
        public async Task<IActionResult> Categories(int? eventId = null)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            var events = await _api.GetEventsAsync();
            ViewBag.SelectedEventId = eventId;
            return View(events);
        }

        [HttpPost]
        public async Task<IActionResult> AddCategory(int eventId, string categoryName)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                TempData["Error"] = "Please provide a category name (e.g., Under 20, Senior, 10km, 21km).";
                return RedirectToAction("Categories", new { eventId });
            }

            await _api.CreateCategoryAsync(eventId, categoryName);
            TempData["Success"] = $"Category '{categoryName}' added to event.";
            return RedirectToAction("Categories", new { eventId });
        }

        [HttpGet]
        public async Task<IActionResult> Enrolments(int? eventId = null)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            var events = await _api.GetEventsAsync();
            var enrolments = await _api.GetEnrolmentsAsync(eventId: eventId);
            ViewBag.Events = events;
            ViewBag.SelectedEventId = eventId;
            return View(enrolments);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int enrolmentId, string status, int? eventId = null)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            await _api.UpdateEnrolmentStatusAsync(enrolmentId, status);
            TempData["Success"] = $"Enrolment #{enrolmentId} status updated to {status}.";
            return RedirectToAction("Enrolments", new { eventId });
        }

        [HttpGet]
        public async Task<IActionResult> Results(int? eventId = null)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            var events = await _api.GetEventsAsync();
            var enrolments = await _api.GetEnrolmentsAsync(eventId: eventId);
            var results = await _api.GetResultsAsync(eventId: eventId);
            ViewBag.Events = events;
            ViewBag.Enrolments = enrolments;
            ViewBag.SelectedEventId = eventId;
            return View(results);
        }

        [HttpPost]
        public async Task<IActionResult> CaptureResult(int enrolmentId, string finishTime, int finishingPosition, int? eventId = null)
        {
            if (!IsAuthorisedOrganiser()) return RedirectToAction("Login", "Account");
            var ok = await _api.RecordResultAsync(enrolmentId, finishTime, finishingPosition);
            TempData[ok ? "Success" : "Error"] = ok
                ? "Official finish time and position published!"
                : "Please enter a valid finish time (HH:MM:SS) and position.";
            return RedirectToAction("Results", new { eventId });
        }
    }
}
