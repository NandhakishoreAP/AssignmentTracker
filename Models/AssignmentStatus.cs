using System.ComponentModel.DataAnnotations;

namespace AssignmentTracker.Models;

public enum AssignmentStatus
{
    [Display(Name = "Not started")]
    NotStarted,

    [Display(Name = "In progress")]
    InProgress,

    [Display(Name = "Submitted")]
    Submitted,

    [Display(Name = "Reviewed")]
    Reviewed,

    [Display(Name = "Blocked")]
    Blocked
}