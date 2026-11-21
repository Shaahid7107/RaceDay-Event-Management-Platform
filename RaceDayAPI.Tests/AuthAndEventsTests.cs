using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RaceDayAPI.Controllers;
using RaceDayAPI.DTOs;
using RaceDayAPI.Helpers;
using Xunit;

namespace RaceDayAPI.Tests;

public class AuthAndEventsTests
{
    [Fact]
    public async Task Register_ValidParticipant_Returns201Created()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new UsersController(context);
        TestHelper.AttachSession(controller);

        var dto = new RegisterDto
        {
            FirstName = "Thabo",
            LastName = "Mbeki",
            Email = "thabo@raceday.co.za",
            Password = "SecurePassword123",
            Role = "Participant"
        };

        var result = await controller.Register(dto);

        var createdResult = Assert.IsType<CreatedResult>(result);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409Conflict()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new UsersController(context);
        TestHelper.AttachSession(controller);

        var dto = new RegisterDto
        {
            FirstName = "Stacey",
            LastName = "Byrne",
            Email = "stacey@raceday.com", // Already seeded
            Password = "Password123",
            Role = "Organiser"
        };

        var result = await controller.Register(dto);

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task Login_ValidCredentials_Returns200OkAndSetsSession()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new UsersController(context);
        TestHelper.AttachSession(controller);

        var dto = new LoginDto
        {
            Email = "stacey@raceday.com",
            Password = "Password123"
        };

        var result = await controller.Login(dto);

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal("Organiser", SessionAuthHelper.GetUserRole(controller.HttpContext));
    }

    [Fact]
    public async Task Login_InvalidPassword_Returns401Unauthorized()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new UsersController(context);
        TestHelper.AttachSession(controller);

        var dto = new LoginDto
        {
            Email = "stacey@raceday.com",
            Password = "WrongPassword999"
        };

        var result = await controller.Login(dto);

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task CreateEvent_AsOrganiser_Returns201Created()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new EventsController(context);
        TestHelper.AttachSession(controller, userId: 1, role: "Organiser");

        var dto = new EventDto
        {
            Name = "Durban Coastal Run",
            Description = "10km beachfront road race",
            EventDate = DateTime.UtcNow.AddDays(30),
            Location = "Durban",
            Distance = 10.0m,
            EventTypeID = 1
        };

        var result = await controller.CreateEvent(dto);

        var createdResult = Assert.IsType<CreatedResult>(result);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);
    }

    [Fact]
    public async Task CreateEvent_AsParticipant_Returns403Forbidden()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new EventsController(context);
        TestHelper.AttachSession(controller, userId: 3, role: "Participant");

        var dto = new EventDto
        {
            Name = "Unauthorized Event",
            Description = "Participants cannot create events",
            EventDate = DateTime.UtcNow.AddDays(15),
            Location = "Johannesburg",
            Distance = 5.0m,
            EventTypeID = 1
        };

        var result = await controller.CreateEvent(dto);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
    }

    [Fact]
    public async Task CreateEvent_Unauthenticated_Returns401Unauthorized()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new EventsController(context);
        TestHelper.AttachSession(controller); // Not logged in

        var dto = new EventDto
        {
            Name = "No Session Event",
            Description = "Unauthenticated attempt",
            EventDate = DateTime.UtcNow.AddDays(10),
            Location = "Pretoria",
            Distance = 21.1m,
            EventTypeID = 1
        };

        var result = await controller.CreateEvent(dto);

        Assert.IsType<UnauthorizedObjectResult>(result);
    }
}