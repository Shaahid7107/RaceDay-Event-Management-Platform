using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RaceDayAPI.Models;

[Table("Enrolments")]
public class Enrolment
{
    [Key]
    public int EnrolmentID { get; set; }

    [Required]
    public int ParticipantID { get; set; }

    [Required]
    public int CategoryID { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Confirmed";

    [ForeignKey("ParticipantID")]
    public User? Participant { get; set; }

    [ForeignKey("CategoryID")]
    public Category? Category { get; set; }
}