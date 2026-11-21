using System.Security.Cryptography;
using System.Text;
using RaceDayAPI.Models;

namespace RaceDayAPI.Data;

public static class DbSeeder
{
    public static void Seed(RaceDayDbContext context)
    {
        context.Database.EnsureCreated();

        if (context.Users.Any())
        {
            return;
        }

        var defaultHash = HashPassword("Password123");

        var users = new List<User>
        {
            new User { FirstName = "Stacey", LastName = "Byrne", Email = "stacey@raceday.com", PasswordHash = defaultHash, UserRole = "Organiser" },
            new User { FirstName = "John", LastName = "Doe", Email = "john@raceday.com", PasswordHash = defaultHash, UserRole = "Organiser" },
            new User { FirstName = "Alice", LastName = "Smith", Email = "alice@gmail.com", PasswordHash = defaultHash, UserRole = "Participant" },
            new User { FirstName = "Bob", LastName = "Jones", Email = "bob@gmail.com", PasswordHash = defaultHash, UserRole = "Participant" }
        };
        context.Users.AddRange(users);
        context.SaveChanges();

        var eventTypes = new List<EventType>
        {
            new EventType { TypeName = "Run" },
            new EventType { TypeName = "Walk" },
            new EventType { TypeName = "Cycle" }
        };
        context.EventTypes.AddRange(eventTypes);
        context.SaveChanges();

        var events = new List<Event>
        {
            new Event
            {
                OrganiserID = users[0].UserID,
                Name = "Soweto Marathon",
                Description = "Annual road race across Soweto heritage landmarks",
                EventDate = new DateTime(2026, 11, 1, 6, 0, 0),
                Location = "Soweto",
                Distance = 42.20m,
                EventTypeID = eventTypes[0].EventTypeID
            },
            new Event
            {
                OrganiserID = users[0].UserID,
                Name = "Cape Town Cycle Tour",
                Description = "Scenic coastal cycling event around the peninsula",
                EventDate = new DateTime(2026, 11, 15, 6, 0, 0),
                Location = "Cape Town",
                Distance = 109.00m,
                EventTypeID = eventTypes[2].EventTypeID
            },
            new Event
            {
                OrganiserID = users[1].UserID,
                Name = "Pretoria Charity Walk",
                Description = "Community 5km family charity walk",
                EventDate = new DateTime(2026, 10, 25, 8, 0, 0),
                Location = "Pretoria",
                Distance = 5.00m,
                EventTypeID = eventTypes[1].EventTypeID
            }
        };
        context.Events.AddRange(events);
        context.SaveChanges();

        var categories = new List<Category>
        {
            new Category { EventID = events[0].EventID, CategoryName = "Open Marathon 42.2km" },
            new Category { EventID = events[0].EventID, CategoryName = "Veterans 21km" },
            new Category { EventID = events[1].EventID, CategoryName = "Elite Cyclists 109km" },
            new Category { EventID = events[1].EventID, CategoryName = "Under 20 Amateur" },
            new Category { EventID = events[2].EventID, CategoryName = "Senior 5km Walk" }
        };
        context.Categories.AddRange(categories);
        context.SaveChanges();

        var enrolments = new List<Enrolment>
        {
            new Enrolment { ParticipantID = users[2].UserID, CategoryID = categories[0].CategoryID, Status = "Confirmed" },
            new Enrolment { ParticipantID = users[3].UserID, CategoryID = categories[2].CategoryID, Status = "Confirmed" },
            new Enrolment { ParticipantID = users[2].UserID, CategoryID = categories[4].CategoryID, Status = "Confirmed" }
        };
        context.Enrolments.AddRange(enrolments);
        context.SaveChanges();

        var results = new List<Result>
        {
            new Result { EnrolmentID = enrolments[0].EnrolmentID, FinishTime = new TimeSpan(3, 15, 22), FinishingPosition = 45 },
            new Result { EnrolmentID = enrolments[1].EnrolmentID, FinishTime = new TimeSpan(2, 45, 10), FinishingPosition = 12 }
        };
        context.Results.AddRange(results);
        context.SaveChanges();
    }

    public static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }
}