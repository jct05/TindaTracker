using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TindaTracker.Models;

public static class RequestStatus
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Rejected = "Rejected";
}

public static class CapitalRanges
{
    public const string Small = "Below PHP 30,000";
    public const string Big = "PHP 30,000 or more";
}

public static class CredentialFiles
{
    // folder (next to the project files, NOT inside wwwroot) where the credential pictures are saved
    public const string FolderName = "UploadedCredentials";
}

[Table("signup_requests")]
public class SignUpRequest
{
    [Key]
    [Column("RequestID")]
    public int RequestID { get; set; }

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
    public string? MiddleName { get; set; }

    [Required]
    [MaxLength(100)]
    [Column("LastName")]
    public string LastName { get; set; } = string.Empty;

    // "Below PHP 30,000" or "PHP 30,000 or more" (bigger stores need the BIR)
    [Required]
    [MaxLength(45)]
    [Column("CapitalRange")]
    public string CapitalRange { get; set; } = string.Empty;

    // file names of the uploaded pictures (null = not submitted)
    [MaxLength(255)]
    [Column("BarangayClearanceFile")]
    public string? BarangayClearanceFile { get; set; }

    [MaxLength(255)]
    [Column("BirFile")]
    public string? BirFile { get; set; }

    [MaxLength(255)]
    [Column("MayorsPermitFile")]
    public string? MayorsPermitFile { get; set; }

    // Pending, Accepted or Rejected
    [Required]
    [MaxLength(20)]
    [Column("Status")]
    public string Status { get; set; } = RequestStatus.Pending;

    [Column("TermsAcceptedAt")]
    public DateTime TermsAcceptedAt { get; set; }

    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Column("ReviewedAt")]
    public DateTime? ReviewedAt { get; set; }

    [MaxLength(100)]
    [Column("ReviewedBy")]
    public string? ReviewedBy { get; set; }

    // text like "Barangay Clearance, BIR" for the tables
    public string DocumentsText()
    {
        var names = new List<string>();
        if (BarangayClearanceFile != null) names.Add("Barangay Clearance");
        if (BirFile != null) names.Add("BIR");
        if (MayorsPermitFile != null) names.Add("Mayor's Permit");
        return string.Join(", ", names);
    }
}
