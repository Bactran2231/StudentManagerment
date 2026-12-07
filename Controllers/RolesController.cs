using Microsoft.AspNetCore.Mvc;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute(Permission = Permissions.RolesManage)]
public sealed class RolesController(IRoleService roleService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await roleService.GetAllAsync(cancellationToken));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateRoleRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", await roleService.GetAllAsync(cancellationToken));
        }

        var result = await roleService.CreateAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(CreateRoleRequest.Name), result.ErrorMessage ?? "Không thể tạo vai trò.");
            return View("Index", await roleService.GetAllAsync(cancellationToken));
        }

        TempData["Notice"] = $"Đã tạo vai trò \"{request.Name.Trim()}\".";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var role = await roleService.GetByIdAsync(id, cancellationToken);
        return role is null ? NotFound() : View(role);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await roleService.UpdateAsync(id, request, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["Notice"] = "Đã cập nhật quyền hạn cho vai trò.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await roleService.DeleteAsync(id, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded
            ? "Đã xóa vai trò."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }
}
