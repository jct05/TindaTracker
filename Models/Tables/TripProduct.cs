using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TindaTracker.Models;

[Table("trip_products")]
public class TripProduct
{
    [Key]
    [Column("TripProductID")]
    public int TripProductID { get; set; }

    [Column("TripID")]
    public int TripID { get; set; }

    [Column("ProductID")]
    public int ProductID { get; set; }

    [Required]
    [MaxLength(45)]
    [Column("UnitType")]
    public string UnitType { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    [Column("Quantity")]
    public int Quantity { get; set; }

    [Range(0, 9999999)]
    [Column("UnitCost", TypeName = "decimal(10,2)")]
    public decimal UnitCost { get; set; }

    // Active means visible Hidden means soft deleted
    [Required]
    [MaxLength(20)]
    [Column("Status")]
    public string Status { get; set; } = RecordStatus.Active;

    [ForeignKey(nameof(TripID))]
    public RestockingTrip? Trip { get; set; }

    [ForeignKey(nameof(ProductID))]
    public Product? Product { get; set; }
}