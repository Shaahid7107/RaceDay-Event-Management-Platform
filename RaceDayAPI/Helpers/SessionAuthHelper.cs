using Microsoft.AspNetCore.Http;

namespace RaceDayAPI.Helpers
{
    public static class SessionAuthHelper
    {
        public const string UserIdKey = "UserID";
        public const string UserRoleKey = "UserRole";
        public const string UserEmailKey = "UserEmail";

        public static void SetUserSession(HttpContext context, int userId, string role, string email = "")
        {
            context.Session.SetInt32(UserIdKey, userId);
            context.Session.SetString(UserRoleKey, role);
            if (!string.IsNullOrEmpty(email))
            {
                context.Session.SetString(UserEmailKey, email);
            }
        }

        public static void ClearSession(HttpContext context)
        {
            context.Session.Clear();
        }

        public static int? GetUserId(HttpContext context)
        {
            var sessionId = context.Session.GetInt32(UserIdKey);
            if (sessionId.HasValue) return sessionId;

            if (context.Request != null && context.Request.Headers.TryGetValue("X-User-Id", out var headerId) && int.TryParse(headerId, out int parsedId))
            {
                return parsedId;
            }
            return null;
        }

        public static string? GetUserRole(HttpContext context)
        {
            var sessionRole = context.Session.GetString(UserRoleKey);
            if (!string.IsNullOrEmpty(sessionRole)) return sessionRole;

            if (context.Request != null && context.Request.Headers.TryGetValue("X-User-Role", out var headerRole) && !string.IsNullOrEmpty(headerRole))
            {
                return headerRole.ToString();
            }
            return null;
        }

        public static bool IsAuthenticated(HttpContext context) => GetUserId(context).HasValue;

        public static bool IsLoggedIn(HttpContext context) => GetUserId(context).HasValue;

        public static bool IsOrganiser(HttpContext context) =>
            string.Equals(GetUserRole(context), "Organiser", System.StringComparison.OrdinalIgnoreCase);

        public static bool IsParticipant(HttpContext context) =>
            string.Equals(GetUserRole(context), "Participant", System.StringComparison.OrdinalIgnoreCase);
    }
}
