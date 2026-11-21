using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using RaceDayMVC.Models;

namespace RaceDayMVC.Services
{
    public class RaceDayApiClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly string _baseUrl;
        private static readonly JsonSerializerOptions _jsonOpts = new() { PropertyNameCaseInsensitive = true };

        public RaceDayApiClient(HttpClient http, IConfiguration config, IHttpContextAccessor httpContextAccessor)
        {
            _http = http;
            _httpContextAccessor = httpContextAccessor;
            _baseUrl = Environment.GetEnvironmentVariable("API_BASE_URL")
                       ?? config["ApiSettings:BaseUrl"]
                       ?? "http://localhost:5037";
            _http.BaseAddress = new Uri(_baseUrl.TrimEnd('/') + "/");
            _http.Timeout = TimeSpan.FromSeconds(10);
        }

        private void AttachSessionHeaders()
        {
            var ctx = _httpContextAccessor.HttpContext;
            if (ctx == null) return;
            var uid = ctx.Session.GetInt32("UserID");
            var role = ctx.Session.GetString("UserRole");
            _http.DefaultRequestHeaders.Remove("X-User-Id");
            _http.DefaultRequestHeaders.Remove("X-User-Role");
            if (uid.HasValue) _http.DefaultRequestHeaders.Add("X-User-Id", uid.Value.ToString());
            if (!string.IsNullOrEmpty(role)) _http.DefaultRequestHeaders.Add("X-User-Role", role);
        }

        public async Task<(bool Success, string Message, UserProfileViewModel? User)> LoginAsync(LoginViewModel model)
        {
            var resp = await _http.PostAsJsonAsync("api/portal/login", new { email = model.Email, password = model.Password });
            if (!resp.IsSuccessStatusCode)
                return (false, "Invalid email address or password. Try stacey@raceday.com or alice@gmail.com (Password123).", null);

            var user = await resp.Content.ReadFromJsonAsync<UserProfileViewModel>(_jsonOpts);
            return (true, "Logged in successfully.", user);
        }

        public async Task<(bool Success, string Message, UserProfileViewModel? User)> RegisterAsync(RegisterViewModel model)
        {
            var resp = await _http.PostAsJsonAsync("api/portal/register", new
            {
                fullName = model.FullName,
                email = model.Email,
                password = model.Password,
                role = model.Role
            });

            if (!resp.IsSuccessStatusCode)
                return (false, "Registration failed. Email may already be registered.", null);

            var user = await resp.Content.ReadFromJsonAsync<UserProfileViewModel>(_jsonOpts);
            return (true, "Account registered successfully.", user);
        }

        public async Task<UserProfileViewModel?> GetUserProfileAsync(int userId)
        {
            AttachSessionHeaders();
            return await _http.GetFromJsonAsync<UserProfileViewModel>($"api/portal/users/{userId}", _jsonOpts);
        }

        public async Task<bool> UpdateUserProfileAsync(UserProfileViewModel model)
        {
            AttachSessionHeaders();
            var resp = await _http.PutAsJsonAsync($"api/portal/users/{model.UserID}", new
            {
                fullName = model.FullName,
                email = model.Email,
                profileImageUrl = model.ProfileImageUrl
            });
            return resp.IsSuccessStatusCode;
        }

        public async Task<string?> UploadFileThroughApiAsync(IFormFile file, int? eventId = null, int? userId = null)
        {
            if (file == null || file.Length == 0) return null;
            AttachSessionHeaders();

            using var content = new MultipartFormDataContent();
            using var stream = file.OpenReadStream();
            var fileContent = new StreamContent(stream);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType ?? "image/jpeg");
            content.Add(fileContent, "file", Path.GetFileName(file.FileName));

            var query = new List<string>();
            if (eventId.HasValue) query.Add($"eventId={eventId.Value}");
            if (userId.HasValue) query.Add($"userId={userId.Value}");
            var url = "api/files/upload" + (query.Any() ? "?" + string.Join("&", query) : "");

            var resp = await _http.PostAsync(url, content);
            if (!resp.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            if (doc.RootElement.TryGetProperty("url", out var urlProp))
                return urlProp.GetString();
            return null;
        }

        public async Task<List<EventItemViewModel>> GetEventsAsync()
        {
            AttachSessionHeaders();
            return await _http.GetFromJsonAsync<List<EventItemViewModel>>("api/portal/events", _jsonOpts) ?? new();
        }

        public async Task<EventItemViewModel?> GetEventByIdAsync(int id)
        {
            AttachSessionHeaders();
            return await _http.GetFromJsonAsync<EventItemViewModel>($"api/portal/events/{id}", _jsonOpts);
        }

        public async Task<int?> CreateEventAsync(EventFormViewModel model, int organiserId, string? bannerUrl)
        {
            AttachSessionHeaders();
            var resp = await _http.PostAsJsonAsync("api/portal/events", new
            {
                organiserID = organiserId,
                name = model.Name,
                description = model.Description,
                eventDate = model.EventDate,
                location = model.Location,
                distance = model.Distance,
                eventTypeID = model.EventTypeID,
                bannerImageUrl = bannerUrl
            });
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            return doc.RootElement.TryGetProperty("eventID", out var idProp) ? idProp.GetInt32() : null;
        }

        public async Task<bool> UpdateEventAsync(EventFormViewModel model, string? bannerUrl)
        {
            AttachSessionHeaders();
            var resp = await _http.PutAsJsonAsync($"api/portal/events/{model.EventID}", new
            {
                name = model.Name,
                description = model.Description,
                eventDate = model.EventDate,
                location = model.Location,
                distance = model.Distance,
                eventTypeID = model.EventTypeID,
                bannerImageUrl = bannerUrl ?? model.ExistingBannerUrl
            });
            return resp.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteEventAsync(int id)
        {
            AttachSessionHeaders();
            var resp = await _http.DeleteAsync($"api/portal/events/{id}");
            return resp.IsSuccessStatusCode;
        }

        public async Task<bool> CreateCategoryAsync(int eventId, string categoryName)
        {
            AttachSessionHeaders();
            var resp = await _http.PostAsJsonAsync("api/portal/categories", new { eventID = eventId, categoryName });
            return resp.IsSuccessStatusCode;
        }

        public async Task<List<EnrolmentItemViewModel>> GetEnrolmentsAsync(int? eventId = null, int? participantId = null)
        {
            AttachSessionHeaders();
            var q = new List<string>();
            if (eventId.HasValue) q.Add($"eventId={eventId.Value}");
            if (participantId.HasValue) q.Add($"participantId={participantId.Value}");
            var url = "api/portal/enrolments" + (q.Any() ? "?" + string.Join("&", q) : "");
            return await _http.GetFromJsonAsync<List<EnrolmentItemViewModel>>(url, _jsonOpts) ?? new();
        }

        public async Task<(bool Success, string Message)> EnrolInEventAsync(int participantId, int categoryId)
        {
            AttachSessionHeaders();
            var resp = await _http.PostAsJsonAsync("api/portal/enrolments", new { participantID = participantId, categoryID = categoryId });
            if (resp.StatusCode == System.Net.HttpStatusCode.Conflict)
                return (false, "You are already enrolled in this event category.");
            if (!resp.IsSuccessStatusCode)
                return (false, "Could not complete enrolment. Please try again.");
            return (true, "Enrolment confirmed! Your entry has been recorded immediately.");
        }

        public async Task<bool> UpdateEnrolmentStatusAsync(int enrolmentId, string status)
        {
            AttachSessionHeaders();
            var resp = await _http.PutAsJsonAsync($"api/portal/enrolments/{enrolmentId}/status", new { status });
            return resp.IsSuccessStatusCode;
        }

        public async Task<List<ResultItemViewModel>> GetResultsAsync(int? participantId = null, int? eventId = null)
        {
            AttachSessionHeaders();
            var q = new List<string>();
            if (participantId.HasValue) q.Add($"participantId={participantId.Value}");
            if (eventId.HasValue) q.Add($"eventId={eventId.Value}");
            var url = "api/portal/results" + (q.Any() ? "?" + string.Join("&", q) : "");
            return await _http.GetFromJsonAsync<List<ResultItemViewModel>>(url, _jsonOpts) ?? new();
        }

        public async Task<bool> RecordResultAsync(int enrolmentId, string finishTime, int finishingPosition)
        {
            AttachSessionHeaders();
            var resp = await _http.PostAsJsonAsync("api/portal/results", new
            {
                enrolmentID = enrolmentId,
                finishTime,
                finishingPosition
            });
            return resp.IsSuccessStatusCode;
        }
    }
}
