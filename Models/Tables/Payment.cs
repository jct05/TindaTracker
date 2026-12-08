using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TindaTracker.Models;

[Table("payments")]
public class Payment
{
    [Key]
    [Column("PaymentID")]
    public int PaymentID { get; set; }

    [Column("UserID")]
    public int UserID { get; set; }

    [Column("DeliveryID")]
    public int DeliveryID { get; set; }

    [Column("PaymentDate", TypeName = "date")]
    public DateTime PaymentDate { get; set; } = DateTime.Today;

    [Range(0.01, 9999999)]
    [Column("Amount", TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(45)]
    [Column("PaymentMethod")]
    public string PaymentMethod { get; set; } = string.Empty;

    [Column("Notes", TypeName = "text")]
    public string? Notes { get; set; }

    // Active means visible, Hidden means soft deleted
    [Required]
    [MaxLength(20)]
    [Column("Status")]
    public string Status { get; set; } = RecordStatus.Active;

    [ForeignKey(nameof(DeliveryID))]
    public Delivery? Delivery { get; set; }

    [ForeignKey(nameof(UserID))]
    public User? User { get; set; }
}