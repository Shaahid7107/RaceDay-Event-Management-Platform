using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace RaceDayMVC.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, MinimumLength = 2)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a role.")]
        public string Role { get; set; } = "Participant";
    }

    public class UserProfileViewModel
    {
        public int UserID { get; set; }
        [Required(ErrorMessage = "Full name is required.")]
        public string FullName { get; set; } = string.Empty;
        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
        public IFormFile? ProfilePictureFile { get; set; }
    }

    public class EventItemViewModel
    {
        public int EventID { get; set; }
        public int OrganiserID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime EventDate { get; set; } = DateTime.Today.AddDays(14);
        public string Location { get; set; } = string.Empty;
        public decimal Distance { get; set; }
        public int EventTypeID { get; set; } = 1;
        public string EventTypeName { get; set; } = "Run";
        public string? BannerImageUrl { get; set; }
        public List<CategoryItemViewModel> Categories { get; set; } = new();
        public int TotalEnrolments { get; set; }
    }

    public class EventFormViewModel
    {
        public int EventID { get; set; }
        [Required(ErrorMessage = "Event name is required.")]
        public string Name { get; set; } = string.Empty;
        [Required(ErrorMessage = "Description is required.")]
        public string Description { get; set; } = string.Empty;
        [Required(ErrorMessage = "Event date is required.")]
        public DateTime EventDate { get; set; } = DateTime.Today.AddDays(21);
        [Required(ErrorMessage = "Location is required.")]
        public string Location { get; set; } = string.Empty;
        [Required(ErrorMessage = "Distance is required.")]
        [Range(0.5, 500, ErrorMessage = "Distance must be between 0.5 km and 500 km.")]
        public decimal Distance { get; set; } = 10.0m;
        [Required(ErrorMessage = "Event type is required.")]
        public int EventTypeID { get; set; } = 1;
        public string? ExistingBannerUrl { get; set; }
        public IFormFile? BannerImageFile { get; set; }
    }

    public class CategoryItemViewModel
    {
        public int CategoryID { get; set; }
        public int EventID { get; set; }
        public string EventName { get; set; } = string.Empty;
        [Required(ErrorMessage = "Category name is required (e.g. Under 20, Senior, 10km, 21km).")]
        public string CategoryName { get; set; } = string.Empty;
    }

    public class EnrolmentItemViewModel
    {
        public int EnrolmentID { get; set; }
        public int ParticipantID { get; set; }
        public string ParticipantName { get; set; } = string.Empty;
        public string ParticipantEmail { get; set; } = string.Empty;
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int EventID { get; set; }
        public string EventName { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = string.Empty;
        public decimal Distance { get; set; }
        public string EventTypeName { get; set; } = string.Empty;
        public DateTime EnrolmentDate { get; set; }
        public string Status { get; set; } = "Confirmed";
    }

    public class ResultItemViewModel
    {
        public int ResultID { get; set; }
        public int EnrolmentID { get; set; }
        public int ParticipantID { get; set; }
        public string ParticipantName { get; set; } = string.Empty;
        public int EventID { get; set; }
        public string EventName { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string FinishTime { get; set; } = "00:45:00";
        public int FinishingPosition { get; set; } = 1;
        public int TotalFinishers { get; set; } = 100;
        public string FormattedPosition => $"{GetOrdinal(FinishingPosition)} out of {Math.Max(TotalFinishers, FinishingPosition)} finishers";

        private static string GetOrdinal(int num)
        {
            if (num <= 0) return num.ToString();
            switch (num % 100)
            {
                case 11:
                case 12:
                case 13:
                    return num + "th";
            }
            return (num % 10) switch
            {
                1 => num + "st",
                2 => num + "nd",
                3 => num + "rd",
                _ => num + "th"
            };
        }
    }
}
