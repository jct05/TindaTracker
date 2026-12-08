using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TindaTracker.Models;

[Table("products")]
public class Product
{
    [Key]
    [Column("ProductID")]
    public int ProductID { get; set; }

    [Column("UserID")]
    public int UserID { get; set; }

    [Column("SupplierID")]
    public int? SupplierID { get; set; }// nullable

    [Required]
    [MaxLength(45)]
    [Column("Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(45)]
    [Column("UnitType")]
    public string UnitType { get; set; } = string.Empty;

    [Required]
    [MaxLength(45)]
    [Column("Category")]
    public string Category { get; set; } = string.Empty;

    [Column("IsPerishable", TypeName = "tinyint(1)")]
    public bool IsPerishable { get; set; }

    [Range(0, int.MaxValue)]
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

    [ForeignKey(nameof(UserID))]
    public User? User { get; set; }

    [ForeignKey(nameof(SupplierID))]
    public Supplier? Supplier { get; set; }
}