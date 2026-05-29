using AssignmentTracker.Models;

namespace AssignmentTracker.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext context)
    {
        if (context.Assignments.Any())
        {
            return;
        }

        context.Assignments.AddRange(
            new Assignment
            {
                Title = "Week 1 onboarding summary",
                InternName = "Demo User",
                AssignedToEmail = "demo.user@local",
                MentorName = "Priya Sharma",
                Company = "TechNova Labs",
                Department = "Product Engineering",
                DueDate = DateTime.Today.AddDays(2),
                Status = AssignmentStatus.InProgress,
                Priority = AssignmentPriority.High,
                Description = "Document team goals, tools, and the first week's learning summary.",
                SubmissionLink = "https://example.com/docs/onboarding"
            },
            new Assignment
            {
                Title = "API integration checklist",
                InternName = "Demo User",
                AssignedToEmail = "demo.user@local",
                MentorName = "Priya Sharma",
                Company = "TechNova Labs",
                Department = "Backend",
                DueDate = DateTime.Today.AddDays(5),
                Status = AssignmentStatus.NotStarted,
                Priority = AssignmentPriority.Normal,
                Description = "Prepare a checklist covering auth, validation, and error handling.",
                SubmissionLink = "https://example.com/docs/checklist"
            },
            new Assignment
            {
                Title = "UI feedback notes",
                InternName = "Mira Iyer",
                AssignedToEmail = "mira.iyer@example.com",
                MentorName = "Meera Iyer",
                Company = "TechNova Labs",
                Department = "Frontend",
                DueDate = DateTime.Today.AddDays(1),
                Status = AssignmentStatus.Submitted,
                Priority = AssignmentPriority.Urgent,
                Description = "Share design and usability notes for the assignment tracker portal.",
                Feedback = "Looks promising. Tighten spacing on mobile before final review.",
                SubmissionLink = "https://example.com/docs/ui-feedback"
            },
            new Assignment
            {
                Title = "Sprint retrospective notes",
                InternName = "Arjun Rao",
                AssignedToEmail = "arjun.rao@example.com",
                MentorName = "Rahul Menon",
                Company = "TechNova Labs",
                Department = "Operations",
                DueDate = DateTime.Today.AddDays(7),
                Status = AssignmentStatus.Blocked,
                Priority = AssignmentPriority.High,
                Description = "Capture blockers, wins, and next sprint improvements."
            }
        );

        context.SaveChanges();
    }
}