using System.ComponentModel.DataAnnotations;

namespace AssignmentTracker.Models;

public class AssignmentSubmission
{
    public int Id { get; set; }

    public int AssignmentId { get; set; }

    [Required]
    [StringLength(200)]
    public string SubmittedByEmail { get; set; } = string.Empty;

    [Required]
    [StringLength(160)]
    public string SubmittedByName { get; set; } = string.Empty;

    [Required]
    [StringLength(24)]
    public string SubmittedByRole { get; set; } = "User";

    [StringLength(500)]
    public string? SubmissionUrl { get; set; }

    [StringLength(500)]
    public string? FilePath { get; set; }

    [StringLength(200)]
    public string? OriginalFileName { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;

    public Assignment Assignment { get; set; } = null!;
}