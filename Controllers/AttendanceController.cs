using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute]
public sealed class AttendanceController(
    ApplicationDbContext db,
    IAttendanceService attendanceService) : Controller
{
    public async Task<IActionResult> Index(int? classId = null, DateTime? date = null, int? period = null, CancellationToken cancellationToken = default)
    {
        var isAdmin = User.IsInRole(SystemRoles.Admin);
        var isTeacher = User.IsInRole(SystemRoles.Teacher);
        var canManage = isAdmin || isTeacher || User.HasPermission(Permissions.AttendanceManage);
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var selectedDate = (date ?? DateTime.Today).Date;

        ViewBag.CanManageAttendance = canManage;
        ViewBag.SelectedDate = selectedDate;

        if (canManage)
        {
            var classesQuery = db.SubjectClasses
                .AsNoTracking()
                .Include(sc => sc.Course)
                .Include(sc => sc.Instructor)
                .Include(sc => sc.Semester)
                .Include(sc => sc.Enrollments)
                    .ThenInclude(e => e.Student)
                .AsQueryable();

            if (!isAdmin)
            {
                classesQuery = classesQuery.Where(sc => sc.Instructor != null && sc.Instructor.Email.ToLower() == email.ToLower());
            }

            var classes = await classesQuery.OrderBy(sc => sc.ClassCode).ToListAsync(cancellationToken);
            var selectedClass = classId.HasValue
                ? classes.FirstOrDefault(c => c.Id == classId.Value) ?? classes.FirstOrDefault()
                : classes.FirstOrDefault();

            var selectedPeriod = period ?? selectedClass?.StartPeriod ?? 1;
            selectedPeriod = Math.Clamp(selectedPeriod, 1, 10);

            IReadOnlyList<AttendanceRecord> sessionRecords = [];
            IReadOnlyList<AttendanceRecord> classHistory = [];
            if (selectedClass is not null)
            {
                sessionRecords = await attendanceService.GetForClassSessionAsync(selectedClass.Id, selectedDate, selectedPeriod, cancellationToken);
                classHistory = await attendanceService.GetHistoryForClassAsync(selectedClass.Id, cancellationToken);
            }

            ViewBag.Classes = classes;
            ViewBag.SelectedClass = selectedClass;
            ViewBag.SelectedPeriod = selectedPeriod;
            ViewBag.SessionRecords = sessionRecords.ToDictionary(r => r.StudentId);
            ViewBag.ClassHistory = classHistory;
            return View();
        }
        else
        {
            var student = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Email.ToLower() == email.ToLower(), cancellationToken);
            var myClasses = student is null
                ? []
                : await db.Enrollments
                    .AsNoTracking()
                    .Include(e => e.SubjectClass)
                        .ThenInclude(sc => sc!.Course)
                    .Include(e => e.SubjectClass)
                        .ThenInclude(sc => sc!.Instructor)
                    .Where(e => e.StudentId == student.Id && e.SubjectClass != null)
                    .Select(e => e.SubjectClass!)
                    .OrderBy(sc => sc.ClassCode)
                    .ToListAsync(cancellationToken);

            var records = await attendanceService.GetForStudentEmailAsync(email, classId, cancellationToken);
            var todayRecords = records.Where(r => r.Date.Date == DateTime.Today).ToList();

            ViewBag.MyClasses = myClasses;
            ViewBag.SelectedClassId = classId;
            ViewBag.StudentRecords = records;
            ViewBag.TodayRecords = todayRecords;
            return View();
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Roles = $"{SystemRoles.Admin},{SystemRoles.Teacher}", Permission = Permissions.AttendanceManage)]
    public async Task<IActionResult> Save(int subjectClassId, DateTime date, int period, IFormCollection form, CancellationToken cancellationToken = default)
    {
        var marks = new List<AttendanceMarkInput>();
        foreach (var key in form.Keys.Where(k => k.StartsWith("status_")))
        {
            if (int.TryParse(key[7..], out var studentId))
            {
                var status = form[key].ToString();
                var notes = form[$"notes_{studentId}"].ToString();
                marks.Add(new AttendanceMarkInput(studentId, status, notes));
            }
        }

        var teacherScope = User.IsInRole(SystemRoles.Admin)
            ? null
            : User.FindFirstValue(ClaimTypes.Email);

        var result = await attendanceService.SaveClassPeriodAttendanceAsync(
            subjectClassId,
            date,
            period,
            marks,
            User.GetUserId(),
            teacherScope,
            cancellationToken);

        var slot = ClassPeriodSchedule.GetSlot(period);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? $"Đã lưu điểm danh Tiết {period} ({slot.Range}) ngày {date:dd/MM/yyyy} và gửi thông báo tới sinh viên."
            : result.ErrorMessage;

        return RedirectToAction(nameof(Index), new { classId = subjectClassId, date = date.ToString("yyyy-MM-dd"), period });
    }
}
