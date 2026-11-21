using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RaceDayAPI.Models;

[Table("Events")]
public class Event
{
    public string? BannerImageUrl { get; set; }
    [Key]
    public int EventID { get; set; }

    [Required]
    public int OrganiserID { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime EventDate { get; set; }

    [Required]
    [MaxLength(100)]
    public string Location { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "decimal(5,2)")]
    public decimal Distance { get; set; }

    [Required]
    public int EventTypeID { get; set; }

    [ForeignKey("OrganiserID")]
    public User? Organiser { get; set; }

    [ForeignKey("EventTypeID")]
    public EventType? EventType { get; set; }

    public ICollection<Category> Categories { get; set; } = new List<Category>();
}
