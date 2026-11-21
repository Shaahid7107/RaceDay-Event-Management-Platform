using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RaceDayMVC.Models;
using RaceDayMVC.Services;

namespace RaceDayMVC.Controllers
{
    public class AccountController : Controller
    {
        private readonly RaceDayApiClient _api;

        public AccountController(RaceDayApiClient api)
        {
            _api = api;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var (success, message, user) = await _api.LoginAsync(model);
                if (!success || user == null)
                {
                    TempData["Error"] = message;
                    return View(model);
                }

                HttpContext.Session.SetInt32("UserID", user.UserID);
                HttpContext.Session.SetString("UserRole", user.Role);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("UserEmail", user.Email);
                if (!string.IsNullOrEmpty(user.ProfileImageUrl))
                    HttpContext.Session.SetString("ProfileImageUrl", user.ProfileImageUrl);

                TempData["Success"] = $"Welcome back, {user.FullName} ({user.Role})!";
                return user.Role == "Organiser"
                    ? RedirectToAction("Dashboard", "Organiser")
                    : RedirectToAction("Index", "Participant");
            }
            catch
            {
                TempData["Error"] = "Unable to connect to RaceDayAPI. Please ensure RaceDayAPI is running on http://localhost:5037.";
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var (success, message, user) = await _api.RegisterAsync(model);
                if (!success || user == null)
                {
                    TempData["Error"] = message;
                    return View(model);
                }

                HttpContext.Session.SetInt32("UserID", user.UserID);
                HttpContext.Session.SetString("UserRole", user.Role);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("UserEmail", user.Email);

                TempData["Success"] = $"Account created as {user.Role}! Welcome to RaceDay SA.";
                return user.Role == "Organiser"
                    ? RedirectToAction("Dashboard", "Organiser")
                    : RedirectToAction("Index", "Participant");
            }
            catch
            {
                TempData["Error"] = "Unable to connect to RaceDayAPI. Please ensure RaceDayAPI is running.";
                return View(model);
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "You have been logged out safely.";
            return RedirectToAction("Login");
        }
    }
}
