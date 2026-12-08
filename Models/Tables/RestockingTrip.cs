using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TindaTracker.Models;

[Table("restocking_trips")]
public class RestockingTrip
{
    [Key]
    [Column("TripID")]
    public int TripID { get; set; }

    [Column("UserID")]
    public int UserID { get; set; }

    [Column("TripDate", TypeName = "date")]
    public DateTime TripDate { get; set; } = DateTime.Today;

    [Required]
    [MaxLength(45)]
    [Column("Destination")]
    public string Destination { get; set; } = string.Empty;

    [Range(0, 9999999)]
    [Column("TravelCost", TypeName = "decimal(10,2)")]
    public decimal TravelCost { get; set; }

    [Column("Note", TypeName = "text")]
    public string? Note { get; set; }

    // Active means visible, Hidden means soft deleted
    [Required]
    [MaxLength(20)]
    [Column("Status")]
    public string Status { get; set; } = RecordStatus.Active;

    [ForeignKey(nameof(UserID))]
    public User? User { get; set; }

    public ICollection<TripProduct> TripProducts { get; set; } = new List<TripProduct>();
}