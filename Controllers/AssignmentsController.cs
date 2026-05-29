using System.Security.Claims;
using AssignmentTracker.Data;
using AssignmentTracker.Models;
using AssignmentTracker.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssignmentTracker.Controllers;

[Authorize(Roles = "Admin,User")]
public class AssignmentsController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public AssignmentsController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<IActionResult> Index(string? status, string? search)
    {
        var query = _context.Assignments.AsNoTracking().AsQueryable();
        var isAdmin = User.IsInRole("Admin");
        var displayName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? string.Empty;
        var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        if (!isAdmin)
        {
            var personalQuery = query.Where(item =>
                (!string.IsNullOrWhiteSpace(userEmail) && item.AssignedToEmail == userEmail) ||
                (!string.IsNullOrWhiteSpace(displayName) && item.InternName == displayName));

            if (await personalQuery.AnyAsync())
            {
                query = personalQuery;
            }
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(item =>
                item.Title.Contains(search) ||
                item.InternName.Contains(search) ||
                item.MentorName.Contains(search) ||
                (item.Company != null && item.Company.Contains(search)) ||
                (item.Department != null && item.Department.Contains(search)));
        }

        if (Enum.TryParse<AssignmentStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(item => item.Status == parsedStatus);
        }

        ViewData["CurrentStatus"] = status;
        ViewData["CurrentSearch"] = search;

        var assignments = await query
            .OrderBy(item => item.DueDate)
            .ThenByDescending(item => item.Priority)
            .ToListAsync();

        return View(assignments);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View(new Assignment
        {
            DueDate = DateTime.Today.AddDays(7)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(Assignment assignment)
    {
        if (!ModelState.IsValid)
        {
            return View(assignment);
        }

        assignment.CreatedAt = DateTime.UtcNow;
        if (assignment.IsCompleted)
        {
            assignment.CompletedAt ??= DateTime.UtcNow;
        }

        _context.Add(assignment);
        await _context.SaveChangesAsync();

        TempData["Flash"] = "Assignment added successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Submit(int id)
    {
        var assignment = await _context.Assignments.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (assignment is null)
        {
            return NotFound();
        }

        if (!CanAccessAssignment(assignment))
        {
            return Forbid();
        }

        var latestSubmission = await _context.AssignmentSubmissions.AsNoTracking()
            .Where(item => item.AssignmentId == id)
            .OrderByDescending(item => item.SubmittedAtUtc)
            .FirstOrDefaultAsync();

        var submissionHistory = await _context.AssignmentSubmissions.AsNoTracking()
            .Where(item => item.AssignmentId == id)
            .OrderByDescending(item => item.SubmittedAtUtc)
            .ToListAsync();

        return View(new AssignmentSubmitViewModel
        {
            AssignmentId = assignment.Id,
            Title = assignment.Title,
            MentorName = assignment.MentorName,
            Company = assignment.Company,
            Department = assignment.Department,
            DueDate = assignment.DueDate,
            Description = assignment.Description,
            CurrentSubmissionUrl = latestSubmission?.SubmissionUrl,
            CurrentFileName = latestSubmission?.OriginalFileName,
            IsAdmin = User.IsInRole("Admin"),
            SubmissionHistory = submissionHistory
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(AssignmentSubmitViewModel model)
    {
        var assignment = await _context.Assignments.FindAsync(model.AssignmentId);
        if (assignment is null)
        {
            return NotFound();
        }

        if (!CanAccessAssignment(assignment))
        {
            return Forbid();
        }

        var isAdmin = User.IsInRole("Admin");
        var hasUrl = !string.IsNullOrWhiteSpace(model.SubmissionUrl);
        var hasNotes = !string.IsNullOrWhiteSpace(model.Notes);
        var hasFile = model.Attachment is not null && model.Attachment.Length > 0;

        if (!hasUrl && !hasNotes && !hasFile)
        {
            ModelState.AddModelError(string.Empty, isAdmin
                ? "Add a response file, URL, or note before saving the review."
                : "Add a file, URL, or notes before submitting.");
        }

        if (!ModelState.IsValid)
        {
            model.Title = assignment.Title;
            model.MentorName = assignment.MentorName;
            model.Company = assignment.Company;
            model.Department = assignment.Department;
            model.DueDate = assignment.DueDate;
            model.Description = assignment.Description;
            return View(model);
        }

        string? filePath = null;
        string? originalFileName = null;

        if (hasFile)
        {
            var uploadsRoot = Path.Combine(_environment.WebRootPath, "submissions", assignment.Id.ToString());
            Directory.CreateDirectory(uploadsRoot);

            var sanitizedFileName = Path.GetFileName(model.Attachment!.FileName);
            var savedFileName = $"{Guid.NewGuid():N}_{sanitizedFileName}";
            var physicalPath = Path.Combine(uploadsRoot, savedFileName);

            await using var stream = System.IO.File.Create(physicalPath);
            await model.Attachment.CopyToAsync(stream);

            filePath = $"/submissions/{assignment.Id}/{savedFileName}";
            originalFileName = sanitizedFileName;
        }

        var now = DateTime.UtcNow;
        var submittedByEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown@local";
        var submittedByName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? submittedByEmail;

        var submission = new AssignmentSubmission
        {
            AssignmentId = assignment.Id,
            SubmittedByEmail = submittedByEmail,
            SubmittedByName = submittedByName,
            SubmittedByRole = isAdmin ? "Admin" : "User",
            SubmissionUrl = model.SubmissionUrl,
            FilePath = filePath,
            OriginalFileName = originalFileName,
            Notes = model.Notes,
            SubmittedAtUtc = now
        };

        _context.AssignmentSubmissions.Add(submission);
        if (!isAdmin)
        {
            assignment.Status = AssignmentStatus.Submitted;
            assignment.CompletedAt = now;
        }

        assignment.SubmissionLink = filePath ?? model.SubmissionUrl;
        await _context.SaveChangesAsync();

        TempData["Flash"] = isAdmin
            ? "Admin response saved and sent to the user."
            : "Assignment submitted and sent to the admin panel.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var assignment = await _context.Assignments.FindAsync(id);
        if (assignment is null)
        {
            return NotFound();
        }

        return View(assignment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, Assignment assignment)
    {
        if (id != assignment.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(assignment);
        }

        var existingAssignment = await _context.Assignments.FindAsync(id);
        if (existingAssignment is null)
        {
            return NotFound();
        }

        existingAssignment.Title = assignment.Title;
        existingAssignment.InternName = assignment.InternName;
        existingAssignment.AssignedToEmail = assignment.AssignedToEmail;
        existingAssignment.MentorName = assignment.MentorName;
        existingAssignment.Company = assignment.Company;
        existingAssignment.Department = assignment.Department;
        existingAssignment.DueDate = assignment.DueDate;
        existingAssignment.Status = assignment.Status;
        existingAssignment.Priority = assignment.Priority;
        existingAssignment.Description = assignment.Description;
        existingAssignment.Feedback = assignment.Feedback;
        existingAssignment.SubmissionLink = assignment.SubmissionLink;
        existingAssignment.CompletedAt = assignment.IsCompleted ? existingAssignment.CompletedAt ?? DateTime.UtcNow : null;

        await _context.SaveChangesAsync();

        TempData["Flash"] = "Assignment updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var assignment = await _context.Assignments.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (assignment is null)
        {
            return NotFound();
        }

        return View(assignment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var assignment = await _context.Assignments.FindAsync(id);
        if (assignment is not null)
        {
            _context.Assignments.Remove(assignment);
            await _context.SaveChangesAsync();
            TempData["Flash"] = "Assignment removed.";
        }

        return RedirectToAction(nameof(Index));
    }

    private bool CanAccessAssignment(Assignment assignment)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var displayName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? string.Empty;

        return (!string.IsNullOrWhiteSpace(userEmail) && string.Equals(assignment.AssignedToEmail, userEmail, StringComparison.OrdinalIgnoreCase))
            || (!string.IsNullOrWhiteSpace(displayName) && string.Equals(assignment.InternName, displayName, StringComparison.OrdinalIgnoreCase));
    }
}
