using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TindaTracker.Models;
public static class RecordStatus
{
    public const string Active = "Active";
    public const string Hidden = "Hidden";
}

[Table("suppliers")]
public class Supplier
{
    [Key]
    [Column("SupplierID")]
    public int SupplierID { get; set; }

    [Column("UserID")]
    public int UserID { get; set; }

    [Required]
    [MaxLength(100)]
    [Column("Name")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    [Column("ContactNumber")]
    public string? ContactNumber { get; set; }

    [MaxLength(255)]
    [Column("Notes")]
    public string? Notes { get; set; }

    // Active means visible, Hidden means soft deleted
    [Required]
    [MaxLength(20)]
    [Column("Status")]
    public string Status { get; set; } = RecordStatus.Active;

    [ForeignKey(nameof(UserID))]
    public User? User { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
    public ICollection<Delivery> Deliveries { get; set; } = new List<Delivery>();
}