using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TindaTracker.Models;

[Table("deliveries")]
public class Delivery
{
    [Key]
    [Column("DeliveryID")]
    public int DeliveryID { get; set; }

    [Column("SupplierID")]
    public int SupplierID { get; set; }

    [Column("UserID")]
    public int UserID { get; set; }

    [Column("DeliveryDate", TypeName = "date")]
    public DateTime DeliveryDate { get; set; } = DateTime.Today;

    [Required]
    [MaxLength(225)]
    [Column("InvoiceNo")]
    public string InvoiceNo { get; set; } = string.Empty;

    // Active means visible, Hidden means soft deleted
    [Required]
    [MaxLength(20)]
    [Column("Status")]
    public string Status { get; set; } = RecordStatus.Active;

    [ForeignKey(nameof(SupplierID))]
    public Supplier? Supplier { get; set; }

    [ForeignKey(nameof(UserID))]
    public User? User { get; set; }

    public ICollection<DeliveryProduct> DeliveryProducts { get; set; } = new List<DeliveryProduct>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}