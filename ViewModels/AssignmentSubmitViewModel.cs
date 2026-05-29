using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using AssignmentTracker.Models;

namespace AssignmentTracker.ViewModels;

public class AssignmentSubmitViewModel
{
    public int AssignmentId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string MentorName { get; set; } = string.Empty;

    public string? Company { get; set; }

    public string? Department { get; set; }

    public DateTime DueDate { get; set; }

    public string? Description { get; set; }

    public string? CurrentSubmissionUrl { get; set; }

    public string? CurrentFileName { get; set; }

    public bool IsAdmin { get; set; }

    public IReadOnlyList<AssignmentSubmission> SubmissionHistory { get; set; } = Array.Empty<AssignmentSubmission>();

    [Display(Name = "Submission URL")]
    [StringLength(500)]
    public string? SubmissionUrl { get; set; }

    [Display(Name = "Notes")]
    [StringLength(1000)]
    public string? Notes { get; set; }

    [Display(Name = "Attachment")]
    public IFormFile? Attachment { get; set; }
}