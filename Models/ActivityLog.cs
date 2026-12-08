using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TindaTracker.Models;

[Table("activity_logs")]
public class ActivityLog
{
    [Key]
    [Column("LogID")]
    public int LogID { get; set; }

    [Required]
    [MaxLength(100)]
    [Column("Username")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    [Column("Action")]
    public string Action { get; set; } = string.Empty;

    [MaxLength(255)]
    [Column("Description")]
    public string? Description { get; set; }

    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}