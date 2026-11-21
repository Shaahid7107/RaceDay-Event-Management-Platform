using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RaceDayAPI.Models;

[Table("Results")]
public class Result
{
    [Key]
    public int ResultID { get; set; }

    [Required]
    public int EnrolmentID { get; set; }

    [Required]
    public TimeSpan FinishTime { get; set; }

    [Required]
    public int FinishingPosition { get; set; }

    [ForeignKey("EnrolmentID")]
    public Enrolment? Enrolment { get; set; }
}