using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDayAPI.Data;
using RaceDayAPI.DTOs;
using RaceDayAPI.Helpers;
using RaceDayAPI.Models;

namespace RaceDayAPI.Controllers;

[ApiController]
[Route("api/enrolments")]
public class EnrolmentsController : ControllerBase
{
    private readonly RaceDayDbContext _context;

    public EnrolmentsController(RaceDayDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Enrols an authenticated Participant into an event by selecting a category. Restricted to Participant role.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EnrolInEvent([FromBody] EnrolmentDto request)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("You must be logged in to enrol in an event.");
        }

        if (SessionAuthHelper.GetUserRole(HttpContext) != "Participant")
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Only Participants are permitted to enrol in events.");
        }

        var participantId = SessionAuthHelper.GetUserId(HttpContext)!.Value;

        var category = await _context.Categories.FindAsync(request.CategoryID);
        if (category == null)
        {
            return NotFound("Selected category does not exist.");
        }

        var alreadyEnrolled = await _context.Enrolments.AnyAsync(e =>
            e.ParticipantID == participantId && e.CategoryID == request.CategoryID);

        if (alreadyEnrolled)
        {
            return Conflict("Participant is already enrolled in this category.");
        }

        var enrolment = new Enrolment
        {
            ParticipantID = participantId,
            CategoryID = request.CategoryID,
            Status = "Confirmed"
        };

        _context.Enrolments.Add(enrolment);
        await _context.SaveChangesAsync();

        return Created($"/api/enrolments/user/{participantId}", enrolment);
    }

    /// <summary>
    /// Retrieves all race enrolments for a specific Participant. Requires authentication.
    /// </summary>
    [HttpGet("user/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetEnrolmentsByUser(int id)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("Authentication required to view enrolments.");
        }

        var enrolments = await _context.Enrolments
            .Include(e => e.Category)
            .Where(e => e.ParticipantID == id)
            .ToListAsync();

        return Ok(enrolments);
    }

    /// <summary>
    /// Retrieves all Participant enrolments for a specific event. Restricted strictly to Organiser role.
    /// </summary>
    [HttpGet("event/{eventId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetEnrolmentsByEvent(int eventId)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("Authentication required to view event enrolments.");
        }

        if (SessionAuthHelper.GetUserRole(HttpContext) != "Organiser")
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Only Organisers can view all enrolments for an event.");
        }

        var enrolments = await _context.Enrolments
            .Include(e => e.Participant)
            .Include(e => e.Category)
            .Where(e => e.Category != null && e.Category.EventID == eventId)
            .ToListAsync();

        return Ok(enrolments);
    }
}