using System.ComponentModel.DataAnnotations;

namespace RaceDayAPI.DTOs;

public class RegisterDto
{
    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "Participant"; // Organiser or Participant
}

public class LoginDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class UpdateProfileDto
{
    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class EventDto
{
    public int OrganiserID { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime EventDate { get; set; }

    [Required]
    public string Location { get; set; } = string.Empty;

    [Required]
    public decimal Distance { get; set; }

    [Required]
    public int EventTypeID { get; set; } // 1 = Run, 2 = Walk, 3 = Cycle
}

public class CategoryDto
{
    [Required]
    public int EventID { get; set; }

    [Required]
    public string CategoryName { get; set; } = string.Empty;
}

public class EnrolmentDto
{
    public int ParticipantID { get; set; }

    [Required]
    public int CategoryID { get; set; }
}

public class ResultDto
{
    [Required]
    public int EnrolmentID { get; set; }

    [Required]
    public string FinishTime { get; set; } = "00:45:00"; // Format HH:mm:ss

    [Required]
    public int FinishingPosition { get; set; }
}