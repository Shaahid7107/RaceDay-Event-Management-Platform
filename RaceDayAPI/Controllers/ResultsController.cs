using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDayAPI.Data;
using RaceDayAPI.DTOs;
using RaceDayAPI.Helpers;
using RaceDayAPI.Models;

namespace RaceDayAPI.Controllers;

[ApiController]
[Route("api/results")]
public class ResultsController : ControllerBase
{
    private readonly RaceDayDbContext _context;

    public ResultsController(RaceDayDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Captures finish time and finishing position for an enrolled Participant. Restricted strictly to Organiser role.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CaptureResult([FromBody] ResultDto request)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("Authentication required to capture race results.");
        }

        if (SessionAuthHelper.GetUserRole(HttpContext) != "Organiser")
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Only Organisers are permitted to capture participant results.");
        }

        var enrolment = await _context.Enrolments.FindAsync(request.EnrolmentID);
        if (enrolment == null)
        {
            return NotFound("Enrolment record not found.");
        }

        if (!TimeSpan.TryParse(request.FinishTime, out var parsedTime))
        {
            return BadRequest("Invalid FinishTime format. Expected HH:mm:ss (e.g., 03:15:22).");
        }

        var result = new Result
        {
            EnrolmentID = request.EnrolmentID,
            FinishTime = parsedTime,
            FinishingPosition = request.FinishingPosition
        };

        _context.Results.Add(result);
        await _context.SaveChangesAsync();

        return Created($"/api/results/user/{enrolment.ParticipantID}", result);
    }

    /// <summary>
    /// Retrieves leaderboard results for a specific race event. Accessible to both roles.
    /// </summary>
    [HttpGet("event/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetResultsByEvent(int id)
    {
        var results = await _context.Results
            .Include(r => r.Enrolment)
                .ThenInclude(e => e!.Category)
            .Include(r => r.Enrolment)
                .ThenInclude(e => e!.Participant)
            .Where(r => r.Enrolment != null && r.Enrolment.Category != null && r.Enrolment.Category.EventID == id)
            .OrderBy(r => r.FinishingPosition)
            .ToListAsync();

        return Ok(results);
    }

    /// <summary>
    /// Retrieves personal race results and finish positions for a specific Participant. Requires authentication.
    /// </summary>
    [HttpGet("user/{userId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetResultsByUser(int userId)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("Authentication required to view personal results.");
        }

        var results = await _context.Results
            .Include(r => r.Enrolment)
                .ThenInclude(e => e!.Category)
            .Where(r => r.Enrolment != null && r.Enrolment.ParticipantID == userId)
            .OrderBy(r => r.FinishingPosition)
            .ToListAsync();

        return Ok(results);
    }
}