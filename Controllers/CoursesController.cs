using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute(Permission = Permissions.CoursesView)]
public sealed class CoursesController(
    ICourseService courseService,
    IInstructorService instructorService,
    IEnrollmentService enrollmentService) : Controller
{
    private const int DefaultPageSize = 8;

    public async Task<IActionResult> Index(string? search = null, int? instructorId = null, int page = 1, CancellationToken cancellationToken = default)
    {
        await PopulateInstructorsAsync(cancellationToken);
        ViewBag.SelectedInstructorId = instructorId;
        return View(await LoadPagedCoursesAsync(search, instructorId, page, cancellationToken));
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var course = await courseService.GetByIdAsync(id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        var enrollments = await enrollmentService.GetByCourseIdAsync(id, cancellationToken);
        return View(new CourseDetailsViewModel
        {
            Course = course,
            Enrollments = enrollments
        });
    }

    [HttpGet]
    [ProtectedRoute(Permission = Permissions.CoursesManage)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await PopulateInstructorsAsync(cancellationToken);
        return View("Index", await LoadPagedCoursesAsync(null, null, 1, cancellationToken));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.CoursesManage)]
    public async Task<IActionResult> Create(Course course, CancellationToken cancellationToken)
    {
        if (!await courseService.IsCourseCodeAvailableAsync(course.CourseCode, cancellationToken: cancellationToken))
        {
            ModelState.AddModelError(nameof(Course.CourseCode), "Mã học phần đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateInstructorsAsync(cancellationToken);
            return View("Index", await LoadPagedCoursesAsync(null, null, 1, cancellationToken));
        }

        await courseService.CreateAsync(course, cancellationToken);
        TempData["Notice"] = "Đã thêm học phần.";
        return RedirectToAction(nameof(Index));
    }

    [ProtectedRoute(Permission = Permissions.CoursesManage)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var course = await courseService.GetByIdAsync(id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        await PopulateInstructorsAsync(cancellationToken);
        return View(course);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.CoursesManage)]
    public async Task<IActionResult> Edit(int id, Course course, CancellationToken cancellationToken)
    {
        if (!await courseService.IsCourseCodeAvailableAsync(course.CourseCode, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(Course.CourseCode), "Mã học phần đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateInstructorsAsync(cancellationToken);
            return View(course);
        }

        if (!await courseService.UpdateAsync(id, course, cancellationToken))
        {
            return NotFound();
        }

        TempData["Notice"] = "Đã cập nhật học phần.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.CoursesManage)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await courseService.DeleteAsync(id, cancellationToken);
        TempData["Notice"] = "Đã xóa học phần.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> ExportCsv(CancellationToken cancellationToken = default)
    {
        var courses = await courseService.GetAllAsync(cancellationToken);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("CourseCode,Name,Credits,Instructor");
        foreach (var c in courses)
        {
            sb.AppendLine($"\"{c.CourseCode.Replace("\"", "\"\"")}\",\"{c.Name.Replace("\"", "\"\"")}\",{c.Credits},\"{(c.Instructor?.FullName ?? "").Replace("\"", "\"\"")}\"");
        }
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"HocPhan_{DateTime.Now:yyyyMMdd}.csv");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.CoursesManage)]
    public async Task<IActionResult> ImportCsv(IFormFile? csvFile, CancellationToken cancellationToken = default)
    {
        if (csvFile is null || csvFile.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn tệp CSV (cột: CourseCode,Name,Credits).";
            return RedirectToAction(nameof(Index));
        }

        var imported = 0;
        var skipped = 0;
        using var reader = new StreamReader(csvFile.OpenReadStream());
        var lineNumber = 0;
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.Split(',').Select(p => p.Trim().Trim('"')).ToArray();
            if (lineNumber == 1 && parts[0].Equals("CourseCode", StringComparison.OrdinalIgnoreCase)) continue;
            if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
            {
                skipped++;
                continue;
            }

            var code = parts[0];
            var name = parts[1];
            var credits = parts.Length >= 3 && int.TryParse(parts[2], out var cr) && cr is >= 1 and <= 12 ? cr : 3;

            if (!await courseService.IsCourseCodeAvailableAsync(code, cancellationToken: cancellationToken))
            {
                skipped++;
                continue;
            }

            await courseService.CreateAsync(new Course { CourseCode = code, Name = name, Credits = credits }, cancellationToken);
            imported++;
        }

        TempData["Notice"] = $"Đã import {imported} học phần từ CSV (bỏ qua {skipped} dòng trùng/không hợp lệ).";
        return RedirectToAction(nameof(Index));
    }

    private async Task<PagedResult<Course>> LoadPagedCoursesAsync(string? search, int? instructorId, int page, CancellationToken cancellationToken)
    {
        var all = await courseService.GetAllAsync(cancellationToken);
        if (instructorId.HasValue)
        {
            all = all.Where(c => c.InstructorId == instructorId.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            all = all.Where(c =>
                c.CourseCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (c.Instructor?.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return PagedResult<Course>.Create(all, page, DefaultPageSize, search?.Trim());
    }

    private async Task PopulateInstructorsAsync(CancellationToken cancellationToken)
    {
        var instructors = await instructorService.GetAllAsync(cancellationToken);
        ViewBag.Instructors = new SelectList(instructors, nameof(Instructor.Id), nameof(Instructor.FullName));
    }
}
