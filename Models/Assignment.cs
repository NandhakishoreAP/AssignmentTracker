using System.ComponentModel.DataAnnotations;

namespace AssignmentTracker.Models;

public class Assignment
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string InternName { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Assigned to email")]
    public string? AssignedToEmail { get; set; }

    [Required]
    [StringLength(100)]
    public string MentorName { get; set; } = string.Empty;

    [StringLength(120)]
    public string? Company { get; set; }

    [StringLength(120)]
    public string? Department { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Due date")]
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(7);

    [Display(Name = "Status")]
    public AssignmentStatus Status { get; set; } = AssignmentStatus.NotStarted;

    [Display(Name = "Priority")]
    public AssignmentPriority Priority { get; set; } = AssignmentPriority.Normal;

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(1000)]
    public string? Feedback { get; set; }

    [StringLength(200)]
    [Display(Name = "Submission link")]
    public string? SubmissionLink { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    public bool IsCompleted => Status is AssignmentStatus.Submitted or AssignmentStatus.Reviewed;
}
