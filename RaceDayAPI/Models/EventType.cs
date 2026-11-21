using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RaceDayAPI.Models;

[Table("EventTypes")]
public class EventType
{
    [Key]
    public int EventTypeID { get; set; }

    [Required]
    [MaxLength(20)]
    public string TypeName { get; set; } = string.Empty; // Run, Walk, Cycle
}