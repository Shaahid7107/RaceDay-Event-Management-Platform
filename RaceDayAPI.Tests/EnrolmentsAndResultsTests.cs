using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDayAPI.Controllers;
using RaceDayAPI.DTOs;
using Xunit;

namespace RaceDayAPI.Tests;

public class EnrolmentsAndResultsTests
{
    [Fact]
    public async Task EnrolInEvent_AsParticipant_Returns201AndRecordsEnrolment()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new EnrolmentsController(context);
        // User 4 (Bob, Participant) enrolling into Category 2 (Veterans 21km)
        TestHelper.AttachSession(controller, userId: 4, role: "Participant");

        var dto = new EnrolmentDto { CategoryID = 2 };

        var result = await controller.EnrolInEvent(dto);

        var createdResult = Assert.IsType<CreatedResult>(result);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);

        var recorded = await context.Enrolments.AnyAsync(e => e.ParticipantID == 4 && e.CategoryID == 2);
        Assert.True(recorded);
    }

    [Fact]
    public async Task EnrolInEvent_DuplicateEnrolment_Returns409Conflict()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new EnrolmentsController(context);
        // User 3 (Alice) is already seeded in Category 1
        TestHelper.AttachSession(controller, userId: 3, role: "Participant");

        var dto = new EnrolmentDto { CategoryID = 1 };

        var result = await controller.EnrolInEvent(dto);

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task EnrolInEvent_AsOrganiser_Returns403Forbidden()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new EnrolmentsController(context);
        TestHelper.AttachSession(controller, userId: 1, role: "Organiser");

        var dto = new EnrolmentDto { CategoryID = 1 };

        var result = await controller.EnrolInEvent(dto);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
    }

    [Fact]
    public async Task CaptureResult_AsOrganiser_Returns201Created()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new ResultsController(context);
        TestHelper.AttachSession(controller, userId: 1, role: "Organiser");

        var dto = new ResultDto
        {
            EnrolmentID = 3,
            FinishTime = "00:32:15",
            FinishingPosition = 5
        };

        var result = await controller.CaptureResult(dto);

        var createdResult = Assert.IsType<CreatedResult>(result);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);
    }

    [Fact]
    public async Task CaptureResult_AsParticipant_Returns403Forbidden()
    {
        using var context = TestHelper.GetInMemoryDbContext();
        var controller = new ResultsController(context);
        TestHelper.AttachSession(controller, userId: 3, role: "Participant");

        var dto = new ResultDto
        {
            EnrolmentID = 3,
            FinishTime = "00:25:00",
            FinishingPosition = 1
        };

        var result = await controller.CaptureResult(dto);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
    }
}