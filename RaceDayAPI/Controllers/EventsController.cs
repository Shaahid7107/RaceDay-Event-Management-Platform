using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDayAPI.Data;
using RaceDayAPI.DTOs;
using RaceDayAPI.Helpers;
using RaceDayAPI.Models;

namespace RaceDayAPI.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly RaceDayDbContext _context;

    public EventsController(RaceDayDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves a list of all race events including event type and available categories. Accessible to both roles.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllEvents()
    {
        var events = await _context.Events
            .Include(e => e.EventType)
            .Include(e => e.Categories)
            .ToListAsync();

        return Ok(events);
    }

    /// <summary>
    /// Retrieves full details for a specific race event by ID. Accessible to both roles.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEventById(int id)
    {
        var raceEvent = await _context.Events
            .Include(e => e.EventType)
            .Include(e => e.Categories)
            .FirstOrDefaultAsync(e => e.EventID == id);

        if (raceEvent == null)
        {
            return NotFound("Event not found.");
        }

        return Ok(raceEvent);
    }

    /// <summary>
    /// Creates a new race event (run, walk, or cycle). Restricted strictly to Organiser role.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateEvent([FromBody] EventDto request)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("Authentication required to create an event.");
        }

        if (SessionAuthHelper.GetUserRole(HttpContext) != "Organiser")
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Only Organisers are permitted to create events.");
        }

        if (request.Distance <= 0)
        {
            return BadRequest("Event distance must be greater than zero.");
        }

        var organiserId = SessionAuthHelper.GetUserId(HttpContext)!.Value;

        var newEvent = new Event
        {
            OrganiserID = organiserId,
            Name = request.Name,
            Description = request.Description,
            EventDate = request.EventDate,
            Location = request.Location,
            Distance = request.Distance,
            EventTypeID = request.EventTypeID
        };

        _context.Events.Add(newEvent);
        await _context.SaveChangesAsync();

        return Created($"/api/events/{newEvent.EventID}", newEvent);
    }

    /// <summary>
    /// Updates an existing race event. Restricted strictly to Organiser role.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateEvent(int id, [FromBody] EventDto request)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("Authentication required to update an event.");
        }

        if (SessionAuthHelper.GetUserRole(HttpContext) != "Organiser")
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Only Organisers are permitted to update events.");
        }

        var existingEvent = await _context.Events.FindAsync(id);
        if (existingEvent == null)
        {
            return NotFound("Event not found.");
        }

        existingEvent.Name = request.Name;
        existingEvent.Description = request.Description;
        existingEvent.EventDate = request.EventDate;
        existingEvent.Location = request.Location;
        existingEvent.Distance = request.Distance;
        existingEvent.EventTypeID = request.EventTypeID;

        await _context.SaveChangesAsync();

        return Ok(existingEvent);
    }

    /// <summary>
    /// Deletes an existing race event. Restricted strictly to Organiser role.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("Authentication required to delete an event.");
        }

        if (SessionAuthHelper.GetUserRole(HttpContext) != "Organiser")
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Only Organisers are permitted to delete events.");
        }

        var existingEvent = await _context.Events.FindAsync(id);
        if (existingEvent == null)
        {
            return NotFound("Event not found.");
        }

        _context.Events.Remove(existingEvent);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Event deleted successfully." });
    }
}