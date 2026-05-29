using AssignmentTracker.Models;

namespace AssignmentTracker.ViewModels;

public class HomeDashboardViewModel
{
    public bool IsAdmin { get; set; }

    public bool IsPersonalized { get; set; }

    public string ModeLabel { get; set; } = string.Empty;

    public int TotalAssignments { get; set; }

    public int InProgressAssignments { get; set; }

    public int CompletedAssignments { get; set; }

    public int DueSoonAssignments { get; set; }

    public int OverdueAssignments { get; set; }

    public IReadOnlyList<Assignment> RecentAssignments { get; set; } = Array.Empty<Assignment>();

    public IReadOnlyList<Assignment> UpcomingAssignments { get; set; } = Array.Empty<Assignment>();
}