using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute]
public sealed class CourseRegistryController(
    ApplicationDbContext db,
    ICourseRegistryService registryService) : Controller
{
    public async Task<IActionResult> Index(int? semesterId = null, string? search = null, CancellationToken cancellationToken = default)
    {
        var semesters = await db.Semesters.AsNoTracking().OrderByDescending(s => s.StartDate).ToListAsync(cancellationToken);
        var activeSemester = semesterId.HasValue
            ? semesters.FirstOrDefault(s => s.Id == semesterId.Value)
            : semesters.FirstOrDefault(s => s.RegistrationStatus == SemesterRegistrationStatuses.Open) ?? semesters.FirstOrDefault();

        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var student = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Email.ToLower() == email.ToLower(), cancellationToken);

        var classes = activeSemester is null
            ? []
            : await db.SubjectClasses
                .AsNoTracking()
                .Include(sc => sc.Course)
                .Include(sc => sc.Instructor)
                .Include(sc => sc.TrainingForm)
                .Include(sc => sc.Enrollments)
                .Where(sc => sc.SemesterId == activeSemester.Id)
                .OrderBy(sc => sc.ClassCode)
                .ToListAsync(cancellationToken);

        var registeredClassIds = student is null
            ? new HashSet<int>()
            : classes.Where(c => c.Enrollments.Any(e => e.StudentId == student.Id)).Select(c => c.Id).ToHashSet();

        var registeredClasses = classes.Where(c => registeredClassIds.Contains(c.Id)).ToList();
        var availableClasses = classes.Where(c => !registeredClassIds.Contains(c.Id)).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            availableClasses = availableClasses.Where(c =>
                c.ClassCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (c.Course?.CourseCode.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Course?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Instructor?.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        var conflictMap = new Dictionary<int, string>();
        foreach (var avail in availableClasses)
        {
            var conflict = registeredClasses.FirstOrDefault(reg => reg.ConflictsWith(avail));
            if (conflict is not null)
            {
                conflictMap[avail.Id] = conflict.ClassCode;
            }
        }

        ViewBag.Semesters = semesters;
        ViewBag.ActiveSemester = activeSemester;
        ViewBag.RegisteredClasses = registeredClasses;
        ViewBag.AvailableClasses = availableClasses;
        ViewBag.ConflictMap = conflictMap;
        ViewBag.Search = search;
        ViewBag.HasStudentProfile = student is not null;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(int subjectClassId, int? semesterId = null, CancellationToken cancellationToken = default)
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var result = await registryService.RegisterStudentAsync(email, subjectClassId, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Đăng ký lớp học phần thành công."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Index), new { semesterId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unregister(int subjectClassId, int? semesterId = null, CancellationToken cancellationToken = default)
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var result = await registryService.UnregisterStudentAsync(email, subjectClassId, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Đã hủy đăng ký lớp học phần."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Index), new { semesterId });
    }
}
