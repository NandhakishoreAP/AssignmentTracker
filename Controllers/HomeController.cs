using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AssignmentTracker.Data;
using AssignmentTracker.Models;
using AssignmentTracker.ViewModels;

namespace AssignmentTracker.Controllers;

[Authorize(Roles = "Admin,User")]
public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        var allAssignments = _context.Assignments.AsNoTracking().ToList();
        var today = DateTime.Today;
        var isAdmin = User.IsInRole("Admin");
        var displayName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? string.Empty;
        var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        var scopedAssignments = allAssignments;
        var personalizedAssignments = allAssignments
            .Where(item => !string.IsNullOrWhiteSpace(userEmail) &&
                string.Equals(item.AssignedToEmail, userEmail, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (!personalizedAssignments.Any() && !string.IsNullOrWhiteSpace(displayName))
        {
            personalizedAssignments = allAssignments
                .Where(item => string.Equals(item.InternName, displayName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!isAdmin && personalizedAssignments.Any())
        {
            scopedAssignments = personalizedAssignments;
        }

        var model = new HomeDashboardViewModel
        {
            IsAdmin = isAdmin,
            IsPersonalized = !isAdmin && personalizedAssignments.Any(),
            ModeLabel = isAdmin
                ? "Admin control room"
                : personalizedAssignments.Any()
                    ? "Your work"
                    : "User overview",
            TotalAssignments = scopedAssignments.Count,
            InProgressAssignments = scopedAssignments.Count(item => item.Status == AssignmentStatus.InProgress),
            CompletedAssignments = scopedAssignments.Count(item => item.IsCompleted),
            DueSoonAssignments = scopedAssignments.Count(item => !item.IsCompleted && item.DueDate.Date <= today.AddDays(3)),
            OverdueAssignments = scopedAssignments.Count(item => !item.IsCompleted && item.DueDate.Date < today),
            RecentAssignments = scopedAssignments
                .OrderByDescending(item => item.CreatedAt)
                .Take(4)
                .ToList(),
            UpcomingAssignments = scopedAssignments
                .Where(item => !item.IsCompleted)
                .OrderBy(item => item.DueDate)
                .Take(5)
                .ToList()
        };

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [AllowAnonymous]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
