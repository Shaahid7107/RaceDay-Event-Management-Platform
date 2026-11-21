using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RaceDayMVC.Services;

namespace RaceDayMVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly RaceDayApiClient _api;

        public HomeController(RaceDayApiClient api)
        {
            _api = api;
        }

        public async Task<IActionResult> Index()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role == "Organiser") return RedirectToAction("Dashboard", "Organiser");
            if (role == "Participant") return RedirectToAction("Index", "Participant");

            try
            {
                var events = await _api.GetEventsAsync();
                return View(events);
            }
            catch
            {
                return View(new System.Collections.Generic.List<RaceDayMVC.Models.EventItemViewModel>());
            }
        }
    }
}
