using Microsoft.AspNetCore.Mvc;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute(Permission = Permissions.InstructorsView)]
public sealed class InstructorsController(
    IInstructorService instructorService,
    IUserService userService) : Controller
{
    private const int DefaultPageSize = 8;

    public async Task<IActionResult> Index(string? search = null, int page = 1, CancellationToken cancellationToken = default) =>
        View(await LoadPagedInstructorsAsync(search, page, cancellationToken));

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.InstructorsManage)]
    public async Task<IActionResult> ProvisionTeacher(ProvisionStudentAccountRequest request, CancellationToken cancellationToken = default)
    {
        request.AccountType = SystemRoles.Teacher;
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ Gmail hợp lệ và Số điện thoại của giảng viên.";
            return RedirectToAction(nameof(Index));
        }

        var result = await userService.ProvisionStudentAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["Notice"] = $"Đã cấp tự động hồ sơ & tài khoản Giảng viên ({result.Email}).";
        TempData["ProvisionedEmail"] = result.Email;
        TempData["ProvisionedPhone"] = result.PhoneNumber;
        TempData["ProvisionedPassword"] = result.GeneratedPassword;
        TempData["ProvisionedName"] = result.FullName;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [ProtectedRoute(Permission = Permissions.InstructorsManage)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        View("Index", await LoadPagedInstructorsAsync(null, 1, cancellationToken));

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.InstructorsManage)]
    public async Task<IActionResult> Create(Instructor instructor, CancellationToken cancellationToken)
    {
        if (!await instructorService.IsEmailAvailableAsync(instructor.Email, cancellationToken: cancellationToken))
        {
            ModelState.AddModelError(nameof(Instructor.Email), "Email giảng viên đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            return View("Index", await LoadPagedInstructorsAsync(null, 1, cancellationToken));
        }

        await instructorService.CreateAsync(instructor, cancellationToken);
        TempData["Notice"] = "Đã thêm giảng viên.";
        return RedirectToAction(nameof(Index));
    }

    [ProtectedRoute(Permission = Permissions.InstructorsManage)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var instructor = await instructorService.GetByIdAsync(id, cancellationToken);
        return instructor is null ? NotFound() : View(instructor);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.InstructorsManage)]
    public async Task<IActionResult> Edit(int id, Instructor instructor, CancellationToken cancellationToken)
    {
        if (!await instructorService.IsEmailAvailableAsync(instructor.Email, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(Instructor.Email), "Email giảng viên đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            return View(instructor);
        }

        if (!await instructorService.UpdateAsync(id, instructor, cancellationToken))
        {
            return NotFound();
        }

        TempData["Notice"] = "Đã cập nhật giảng viên.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.InstructorsManage)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await instructorService.DeleteAsync(id, cancellationToken);
        TempData["Notice"] = "Đã xóa giảng viên. Các học phần được giao sẽ bỏ trống giảng viên.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<PagedResult<Instructor>> LoadPagedInstructorsAsync(string? search, int page, CancellationToken cancellationToken)
    {
        var all = await instructorService.GetAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            all = all.Where(i =>
                i.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.Department.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return PagedResult<Instructor>.Create(all, page, DefaultPageSize, search?.Trim());
    }
}
