using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TindaTracker.Models;

public static class Roles
{
    public const string SysAdmin = "Admin";
    public const string Owner = "Owner";
}

[Table("users")]
[Index(nameof(Username), IsUnique = true)]
public class User
{
    [Key]
    [Column("UserID")]
    public int UserID { get; set; }

    [Required]
    [MaxLength(100)]
    [Column("Username")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    [Column("PasswordHash")]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    [Column("FirstName")]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    [Column("MiddleName")]
    public string? MiddleName { get; set; }// optional

    [Required]
    [MaxLength(100)]
    [Column("LastName")]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    [Column("Role")]
    public string Role { get; set; } = Roles.Owner;

    // true = can log in, false = deactivated
    [Column("IsActive", TypeName = "tinyint(1)")]
    public bool IsActive { get; set; } = true;

    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}