using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDayAPI.Data;
using RaceDayAPI.DTOs;
using RaceDayAPI.Helpers;
using RaceDayAPI.Models;

namespace RaceDayAPI.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly RaceDayDbContext _context;

    public UsersController(RaceDayDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Registers a new user account as either an Organiser or a Participant with a SHA-256 hashed password.
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Email and password are required.");
        }

        if (request.Role != "Organiser" && request.Role != "Participant")
        {
            return BadRequest("Role must be either 'Organiser' or 'Participant'.");
        }

        if (await _context.Users.AnyAsync(u => u.Email == request.Email))
        {
            return Conflict("Email is already registered.");
        }

        var passwordHash = HashPassword(request.Password);

        var user = new User
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            PasswordHash = passwordHash,
            UserRole = request.Role
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Created($"/api/users/profile/{user.UserID}", new
        {
            user.UserID,
            user.FirstName,
            user.LastName,
            user.Email,
            user.UserRole
        });
    }

    /// <summary>
    /// Authenticates a registered user and establishes a server-side session storing UserID and UserRole.
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginDto request)
    {
        var passwordHash = HashPassword(request.Password);

        var user = await _context.Users.FirstOrDefaultAsync(u =>
            u.Email == request.Email &&
            u.PasswordHash == passwordHash);

        if (user == null)
        {
            return Unauthorized("Invalid email or password.");
        }

        SessionAuthHelper.SetUserSession(HttpContext, user.UserID, user.UserRole);

        return Ok(new
        {
            message = "Login successful. Session created.",
            userId = user.UserID,
            firstName = user.FirstName,
            lastName = user.LastName,
            email = user.Email,
            role = user.UserRole
        });
    }

    /// <summary>
    /// Clears the current user's active session.
    /// </summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Logout()
    {
        HttpContext.Session?.Clear();
        return Ok(new { message = "Logged out successfully." });
    }

    /// <summary>
    /// Retrieves personal profile details for the authenticated Organiser or Participant.
    /// </summary>
    [HttpGet("profile/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfile(int id)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("You must be logged in to view profile information.");
        }

        var loggedInUserId = SessionAuthHelper.GetUserId(HttpContext);
        if (loggedInUserId != id)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "You can only view your own profile.");
        }

        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound("User not found.");
        }

        return Ok(new
        {
            user.UserID,
            user.FirstName,
            user.LastName,
            user.Email,
            user.UserRole
        });
    }

    /// <summary>
    /// Updates personal profile information for the authenticated Organiser or Participant.
    /// </summary>
    [HttpPut("profile/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile(int id, [FromBody] UpdateProfileDto request)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("You must be logged in to update profile information.");
        }

        var loggedInUserId = SessionAuthHelper.GetUserId(HttpContext);
        if (loggedInUserId != id)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "You can only update your own profile.");
        }

        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound("User not found.");
        }

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.Email = request.Email;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            user.UserID,
            user.FirstName,
            user.LastName,
            user.Email,
            user.UserRole
        });
    }

    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }
}