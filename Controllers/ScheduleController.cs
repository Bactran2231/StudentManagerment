using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute]
public sealed class ScheduleController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(int? semesterId = null, CancellationToken cancellationToken = default)
    {
        var semesters = await db.Semesters.AsNoTracking().OrderByDescending(s => s.StartDate).ToListAsync(cancellationToken);
        var activeSemesterId = semesterId ?? semesters.FirstOrDefault()?.Id;

        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var isAdmin = User.IsInRole(SystemRoles.Admin);
        var isInstructor = User.IsInRole(SystemRoles.Teacher) && !isAdmin;

        IReadOnlyList<SubjectClass> classes = [];
        if (activeSemesterId.HasValue)
        {
            var query = db.SubjectClasses
                .AsNoTracking()
                .Include(sc => sc.Course)
                .Include(sc => sc.Instructor)
                .Include(sc => sc.Semester)
                .Where(sc => sc.SemesterId == activeSemesterId.Value);

            if (isAdmin)
            {
                classes = await query.OrderBy(sc => sc.DayOfWeek).ThenBy(sc => sc.StartPeriod).ToListAsync(cancellationToken);
            }
            else if (isInstructor)
            {
                classes = await query
                    .Where(sc => sc.Instructor != null && sc.Instructor.Email.ToLower() == email.ToLower())
                    .OrderBy(sc => sc.DayOfWeek).ThenBy(sc => sc.StartPeriod)
                    .ToListAsync(cancellationToken);
            }
            else
            {
                var studentId = await db.Students
                    .Where(s => s.Email.ToLower() == email.ToLower())
                    .Select(s => (int?)s.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                if (studentId.HasValue)
                {
                    var enrolledClassIds = await db.Enrollments
                        .Where(e => e.StudentId == studentId.Value && e.SubjectClassId != null)
                        .Select(e => e.SubjectClassId!.Value)
                        .ToListAsync(cancellationToken);

                    classes = await query
                        .Where(sc => enrolledClassIds.Contains(sc.Id))
                        .OrderBy(sc => sc.DayOfWeek).ThenBy(sc => sc.StartPeriod)
                        .ToListAsync(cancellationToken);
                }
            }
        }

        ViewBag.Semesters = semesters;
        ViewBag.SelectedSemesterId = activeSemesterId;
        return View(classes);
    }
}
