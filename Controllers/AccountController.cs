using Microsoft.AspNetCore.Mvc;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute]
public sealed class AccountController(IUserService userService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var user = await userService.GetByIdAsync(User.GetUserId(), cancellationToken);
        if (user is null)
        {
            return RedirectToAction("Login", "Auth");
        }

        var permissions = string.Equals(user.Role?.Name, SystemRoles.Admin, StringComparison.OrdinalIgnoreCase)
            ? Permissions.All.Select(p => p.Key).ToList()
            : Permissions.Parse(user.Role?.Permissions).ToList();

        return View(new ProfileViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role?.Name ?? SystemRoles.Student,
            Permissions = permissions,
            CreatedAt = user.CreatedAt
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Vui lòng nhập họ và tên hợp lệ.";
            return RedirectToAction(nameof(Profile));
        }

        var result = await userService.UpdateProfileAsync(User.GetUserId(), request, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Đã cập nhật hồ sơ cá nhân."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Thông tin mật khẩu không hợp lệ.";
            TempData["Error"] = firstError;
            return RedirectToAction(nameof(Profile));
        }

        var result = await userService.ChangePasswordAsync(User.GetUserId(), request, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Đã đổi mật khẩu thành công."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Profile));
    }
}
