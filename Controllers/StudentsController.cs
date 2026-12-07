using Microsoft.AspNetCore.Mvc;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute(Permission = Permissions.StudentsView)]
public sealed class StudentsController(
    IStudentService studentService,
    IEnrollmentService enrollmentService,
    IUserService userService) : Controller
{
    private const int DefaultPageSize = 8;

    public async Task<IActionResult> Index(string? search = null, int page = 1, CancellationToken cancellationToken = default)
    {
        var paged = await LoadPagedStudentsAsync(search, page, cancellationToken);
        return View(paged);
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var student = await studentService.GetByIdAsync(id, cancellationToken);
        if (student is null)
        {
            return NotFound();
        }

        var enrollments = await enrollmentService.GetByStudentIdAsync(id, cancellationToken);
        return View(new StudentDetailsViewModel
        {
            Student = student,
            Enrollments = enrollments
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.StudentsManage)]
    public async Task<IActionResult> ProvisionStudent(ProvisionStudentAccountRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ Gmail hợp lệ và Số điện thoại của sinh viên.";
            return RedirectToAction(nameof(Index));
        }

        var result = await userService.ProvisionStudentAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["Notice"] = $"Đã cấp tự động hồ sơ & tài khoản Sinh viên {result.StudentCode} ({result.Email}).";
        TempData["ProvisionedStudentCode"] = result.StudentCode;
        TempData["ProvisionedEmail"] = result.Email;
        TempData["ProvisionedPhone"] = result.PhoneNumber;
        TempData["ProvisionedPassword"] = result.GeneratedPassword;
        TempData["ProvisionedName"] = result.FullName;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [ProtectedRoute(Permission = Permissions.StudentsManage)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        View("Index", await LoadPagedStudentsAsync(null, 1, cancellationToken));

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.StudentsManage)]
    public async Task<IActionResult> Create(Student student, CancellationToken cancellationToken)
    {
        if (!await studentService.IsStudentCodeAvailableAsync(student.StudentCode, cancellationToken: cancellationToken))
        {
            ModelState.AddModelError(nameof(Student.StudentCode), "Mã sinh viên đã tồn tại.");
        }

        if (!await studentService.IsEmailAvailableAsync(student.Email, cancellationToken: cancellationToken))
        {
            ModelState.AddModelError(nameof(Student.Email), "Email sinh viên đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            return View("Index", await LoadPagedStudentsAsync(null, 1, cancellationToken));
        }

        await studentService.CreateAsync(student, cancellationToken);
        TempData["Notice"] = "Đã thêm sinh viên.";
        return RedirectToAction(nameof(Index));
    }

    [ProtectedRoute(Permission = Permissions.StudentsManage)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var student = await studentService.GetByIdAsync(id, cancellationToken);
        return student is null ? NotFound() : View(student);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.StudentsManage)]
    public async Task<IActionResult> Edit(int id, Student student, CancellationToken cancellationToken)
    {
        if (!await studentService.IsStudentCodeAvailableAsync(student.StudentCode, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(Student.StudentCode), "Mã sinh viên đã tồn tại.");
        }

        if (!await studentService.IsEmailAvailableAsync(student.Email, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(Student.Email), "Email sinh viên đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            return View(student);
        }

        if (!await studentService.UpdateAsync(id, student, cancellationToken))
        {
            return NotFound();
        }

        TempData["Notice"] = "Đã cập nhật sinh viên.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.StudentsManage)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await studentService.DeleteAsync(id, cancellationToken);
        TempData["Notice"] = "Đã xóa sinh viên.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<PagedResult<Student>> LoadPagedStudentsAsync(string? search, int page, CancellationToken cancellationToken)
    {
        var all = await studentService.GetAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            all = all.Where(s =>
                s.StudentCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (s.PhoneNumber?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return PagedResult<Student>.Create(all, page, DefaultPageSize, search?.Trim());
    }
}
