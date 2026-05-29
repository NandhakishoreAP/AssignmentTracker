using System.ComponentModel.DataAnnotations;

namespace AssignmentTracker.Models;

public enum AssignmentPriority
{
    [Display(Name = "Low")]
    Low,

    [Display(Name = "Normal")]
    Normal,

    [Display(Name = "High")]
    High,

    [Display(Name = "Urgent")]
    Urgent
}