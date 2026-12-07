using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute]
public sealed class EnrollmentsController(
    IEnrollmentService enrollmentService,
    IStudentService studentService,
    ICourseService courseService) : Controller
{
    private const int DefaultPageSize = 10;

    public async Task<IActionResult> Index(
        string? search = null,
        int? courseId = null,
        string? status = null,
        string? scope = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        await PopulateDropdownsAsync(cancellationToken);
        ViewBag.SelectedCourseId = courseId;
        ViewBag.SelectedStatus = status;
        ViewBag.SelectedScope = scope;
        return View(await LoadPagedEnrollmentsAsync(search, courseId, status, scope, page, cancellationToken));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.EnrollmentsManage)]
    public async Task<IActionResult> Create(CreateEnrollmentRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(cancellationToken);
            return View("Index", await LoadPagedEnrollmentsAsync(null, null, null, null, 1, cancellationToken));
        }

        var result = await enrollmentService.EnrollAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể ghi danh.");
            await PopulateDropdownsAsync(cancellationToken);
            return View("Index", await LoadPagedEnrollmentsAsync(null, null, null, null, 1, cancellationToken));
        }

        TempData["Notice"] = "Đã thêm sinh viên vào học phần.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [ProtectedRoute(Permission = Permissions.EnrollmentsGrade)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var enrollment = await enrollmentService.GetByIdAsync(id, cancellationToken);
        if (enrollment is null)
        {
            return NotFound();
        }

        if (!CanGradeEnrollment(enrollment))
        {
            TempData["Error"] = "Bạn chỉ có quyền chấm điểm học phần do mình phụ trách.";
            return RedirectToAction(nameof(Index));
        }

        return View(enrollment);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.EnrollmentsGrade)]
    public async Task<IActionResult> Edit(int id, UpdateEnrollmentRequest request, CancellationToken cancellationToken)
    {
        var enrollment = await enrollmentService.GetByIdAsync(id, cancellationToken);
        if (enrollment is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            enrollment.Score = request.Score;
            enrollment.Status = request.Status;
            enrollment.Notes = request.Notes;
            return View(enrollment);
        }

        var instructorScope = User.HasPermission(Permissions.EnrollmentsManage)
            ? null
            : User.FindFirstValue(ClaimTypes.Email);

        var result = await enrollmentService.UpdateAsync(id, request, instructorScope, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể cập nhật ghi danh.");
            enrollment.Score = request.Score;
            enrollment.Status = request.Status;
            enrollment.Notes = request.Notes;
            return View(enrollment);
        }

        TempData["Notice"] = "Đã cập nhật điểm và trạng thái ghi danh.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.EnrollmentsManage)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await enrollmentService.UnenrollAsync(id, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Đã xóa ghi danh khỏi học phần."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    private bool CanGradeEnrollment(Enrollment enrollment)
    {
        if (User.HasPermission(Permissions.EnrollmentsManage))
        {
            return true;
        }

        var email = User.FindFirstValue(ClaimTypes.Email);
        return !string.IsNullOrWhiteSpace(email) &&
               string.Equals(enrollment.Course?.Instructor?.Email, email, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<PagedResult<Enrollment>> LoadPagedEnrollmentsAsync(
        string? search,
        int? courseId,
        string? status,
        string? scope,
        int page,
        CancellationToken cancellationToken)
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        IReadOnlyList<Enrollment> list;

        if (!User.HasPermission(Permissions.EnrollmentsView))
        {
            list = await enrollmentService.GetForStudentEmailAsync(email, cancellationToken);
        }
        else if (string.Equals(scope, "mine", StringComparison.OrdinalIgnoreCase) && User.IsInRole(SystemRoles.Teacher))
        {
            list = await enrollmentService.GetForInstructorEmailAsync(email, cancellationToken);
        }
        else
        {
            list = await enrollmentService.GetAllAsync(cancellationToken);
        }

        if (courseId.HasValue)
        {
            list = list.Where(e => e.CourseId == courseId.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            list = list.Where(e => string.Equals(e.Status, status, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            list = list.Where(e =>
                (e.Student?.StudentCode.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (e.Student?.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (e.Course?.CourseCode.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (e.Course?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (e.Notes?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return PagedResult<Enrollment>.Create(list, page, DefaultPageSize, search?.Trim());
    }

    private async Task PopulateDropdownsAsync(CancellationToken cancellationToken)
    {
        var students = await studentService.GetAllAsync(cancellationToken);
        var courses = await courseService.GetAllAsync(cancellationToken);

        ViewBag.Students = students
            .Select(s => new SelectListItem($"{s.StudentCode} · {s.FullName}", s.Id.ToString()))
            .ToList();
        ViewBag.Courses = courses
            .Select(c => new SelectListItem($"{c.CourseCode} · {c.Name}", c.Id.ToString()))
            .ToList();
    }
}
