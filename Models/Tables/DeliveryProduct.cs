using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TindaTracker.Models;

[Table("delivery_products")]
public class DeliveryProduct
{
    [Key]
    [Column("DeliveryProductID")]
    public int DeliveryProductID { get; set; }

    [Column("DeliveryID")]
    public int DeliveryID { get; set; }

    [Column("UserID")]
    public int UserID { get; set; }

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

    // Active means visible, Hidden means soft deleted
    [Required]
    [MaxLength(20)]
    [Column("Status")]
    public string Status { get; set; } = RecordStatus.Active;

    [ForeignKey(nameof(DeliveryID))]
    public Delivery? Delivery { get; set; }

    [ForeignKey(nameof(ProductID))]
    public Product? Product { get; set; }

    [ForeignKey(nameof(UserID))]
    public User? User { get; set; }
}