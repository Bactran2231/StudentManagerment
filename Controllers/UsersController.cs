using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute(Permission = Permissions.UsersManage)]
public sealed class UsersController(IUserService userService, IRoleService roleService) : Controller
{
    private const int DefaultPageSize = 10;

    public async Task<IActionResult> Index(string? search = null, int? roleId = null, int page = 1, CancellationToken cancellationToken = default)
    {
        await PopulateRolesAsync(cancellationToken);
        ViewBag.SelectedRoleId = roleId;
        return View(await LoadPagedUsersAsync(search, roleId, page, cancellationToken));
    }

    [HttpPost, ValidateAntiForgeryToken]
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

        var roleLabel = string.Equals(result.AccountType, SystemRoles.Teacher, StringComparison.OrdinalIgnoreCase) ? "Giảng viên (Teacher)" : "Sinh viên (Student)";
        TempData["Notice"] = $"Đã cấp tự động tài khoản {roleLabel}: {result.Email}.";
        TempData["ProvisionedRole"] = roleLabel;
        TempData["ProvisionedStudentCode"] = result.StudentCode;
        TempData["ProvisionedEmail"] = result.Email;
        TempData["ProvisionedPhone"] = result.PhoneNumber;
        TempData["ProvisionedPassword"] = result.GeneratedPassword;
        TempData["ProvisionedName"] = result.FullName;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminCreateUserRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateRolesAsync(cancellationToken);
            return View("Index", await LoadPagedUsersAsync(null, null, 1, cancellationToken));
        }

        var result = await userService.CreateAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể tạo tài khoản.");
            await PopulateRolesAsync(cancellationToken);
            return View("Index", await LoadPagedUsersAsync(null, null, 1, cancellationToken));
        }

        TempData["Notice"] = "Đã tạo tài khoản người dùng (và hồ sơ liên kết nếu là Sinh viên/Giảng viên).";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var user = await userService.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        await PopulateRolesAsync(cancellationToken);
        return View(user);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await userService.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulateRolesAsync(cancellationToken);
            return View(user);
        }

        var result = await userService.UpdateDetailsAsync(id, User.GetUserId(), request, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể cập nhật tài khoản.");
            await PopulateRolesAsync(cancellationToken);
            return View(user);
        }

        TempData["Notice"] = "Đã cập nhật thông tin tài khoản.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Mật khẩu mới phải có tối thiểu 6 ký tự.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        var result = await userService.ResetPasswordAsync(id, request, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Đã đặt lại mật khẩu cho tài khoản."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRole(int id, UpdateUserRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await userService.UpdateRoleAndStatusAsync(id, User.GetUserId(), request, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Đã cập nhật phân quyền tài khoản."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await userService.DeleteAsync(id, User.GetUserId(), cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Đã xóa tài khoản."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    private async Task<PagedResult<User>> LoadPagedUsersAsync(string? search, int? roleId, int page, CancellationToken cancellationToken)
    {
        var all = await userService.GetAllAsync(cancellationToken);
        if (roleId.HasValue)
        {
            all = all.Where(u => u.RoleId == roleId.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            all = all.Where(u =>
                u.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (u.Role?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return PagedResult<User>.Create(all, page, DefaultPageSize, search?.Trim());
    }

    private async Task PopulateRolesAsync(CancellationToken cancellationToken)
    {
        var roles = await roleService.GetAllAsync(cancellationToken);
        ViewBag.Roles = roles.Select(r => new SelectListItem(r.Name, r.Id.ToString())).ToList();
        ViewBag.AllRoles = roles;
    }
}
