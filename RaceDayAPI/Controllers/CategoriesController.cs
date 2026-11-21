using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDayAPI.Data;
using RaceDayAPI.DTOs;
using RaceDayAPI.Helpers;
using RaceDayAPI.Models;

namespace RaceDayAPI.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly RaceDayDbContext _context;

    public CategoriesController(RaceDayDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves all available race categories across events. Accessible to both roles.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllCategories()
    {
        var categories = await _context.Categories.ToListAsync();
        return Ok(categories);
    }

    /// <summary>
    /// Retrieves available age and distance categories for a specific event. Accessible to both roles.
    /// </summary>
    [HttpGet("event/{eventId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategoriesByEvent(int eventId)
    {
        var categories = await _context.Categories
            .Where(c => c.EventID == eventId)
            .ToListAsync();

        return Ok(categories);
    }

    /// <summary>
    /// Adds a new age or distance category to an event. Restricted strictly to Organiser role.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateCategory([FromBody] CategoryDto request)
    {
        if (!SessionAuthHelper.IsAuthenticated(HttpContext))
        {
            return Unauthorized("Authentication required to add a category.");
        }

        if (SessionAuthHelper.GetUserRole(HttpContext) != "Organiser")
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Only Organisers can define event categories.");
        }

        var eventExists = await _context.Events.AnyAsync(e => e.EventID == request.EventID);
        if (!eventExists)
        {
            return NotFound("Target event does not exist.");
        }

        var category = new Category
        {
            EventID = request.EventID,
            CategoryName = request.CategoryName
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        return Created($"/api/categories/event/{category.EventID}", category);
    }
}