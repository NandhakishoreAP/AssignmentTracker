using AssignmentTracker.Data;
using AssignmentTracker.Models;
using AssignmentTracker.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssignmentTracker.Controllers;

[Authorize(Roles = "Admin")]
public class ReportsController : Controller
{
    private readonly AppDbContext _context;

    public ReportsController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var assignments = await _context.Assignments.AsNoTracking().ToListAsync();
        var today = DateTime.Today;

        var model = new ReportsViewModel
        {
            TotalAssignments = assignments.Count,
            CompletedAssignments = assignments.Count(item => item.IsCompleted),
            InProgressAssignments = assignments.Count(item => item.Status == AssignmentStatus.InProgress),
            DueSoonAssignments = assignments.Count(item => !item.IsCompleted && item.DueDate.Date <= today.AddDays(3)),
            OverdueAssignments = assignments.Count(item => !item.IsCompleted && item.DueDate.Date < today),
            UpcomingAssignments = assignments.Where(item => !item.IsCompleted).OrderBy(item => item.DueDate).Take(5).ToList(),
            OverdueItems = assignments.Where(item => !item.IsCompleted && item.DueDate.Date < today).OrderBy(item => item.DueDate).ToList(),
            MentorLoads = assignments
                .GroupBy(item => item.MentorName)
                .OrderByDescending(group => group.Count())
                .Select(group => new MentorLoadViewModel
                {
                    MentorName = group.Key,
                    AssignmentCount = group.Count()
                })
                .Take(5)
                .ToList()
        };

        return View(model);
    }
}