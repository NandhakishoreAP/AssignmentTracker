using AssignmentTracker.Models;

namespace AssignmentTracker.ViewModels;

public class ReportsViewModel
{
    public int TotalAssignments { get; set; }

    public int CompletedAssignments { get; set; }

    public int InProgressAssignments { get; set; }

    public int DueSoonAssignments { get; set; }

    public int OverdueAssignments { get; set; }

    public IReadOnlyList<Assignment> UpcomingAssignments { get; set; } = Array.Empty<Assignment>();

    public IReadOnlyList<Assignment> OverdueItems { get; set; } = Array.Empty<Assignment>();

    public IReadOnlyList<MentorLoadViewModel> MentorLoads { get; set; } = Array.Empty<MentorLoadViewModel>();
}