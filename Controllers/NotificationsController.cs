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
public sealed class NotificationsController(
    ApplicationDbContext db,
    INotificationService notificationService) : Controller
{
    public async Task<IActionResult> Index(string? type = null, string? search = null, CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        var role = User.FindFirstValue(ClaimTypes.Role) ?? SystemRoles.Student;
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        var items = await notificationService.GetVisibleForUserAsync(userId, role, email, type, search, cancellationToken);
        var readIds = await notificationService.GetReadNotificationIdsAsync(userId, cancellationToken);

        ViewBag.ReadIds = readIds;
        ViewBag.SelectedType = type;
        ViewBag.Search = search;
        ViewBag.CanCreate = User.HasPermission(Permissions.NotificationsManage) || User.IsInRole(SystemRoles.Teacher);
        ViewBag.Classes = await db.SubjectClasses.AsNoTracking().OrderBy(sc => sc.ClassCode).ToListAsync(cancellationToken);
        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string title, string content, string type, string? targetRole, int? subjectClassId, CancellationToken cancellationToken = default)
    {
        if (!User.HasPermission(Permissions.NotificationsManage) && !User.IsInRole(SystemRoles.Teacher))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ tiêu đề và nội dung thông báo.";
            return RedirectToAction(nameof(Index));
        }

        await notificationService.CreateAsync(title, content, type, targetRole, subjectClassId, User.GetUserId(), cancellationToken);
        TempData["Notice"] = "Đã gửi thông báo mới.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id, CancellationToken cancellationToken = default)
    {
        await notificationService.MarkAsReadAsync(id, User.GetUserId(), cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken = default)
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? SystemRoles.Student;
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        await notificationService.MarkAllAsReadAsync(User.GetUserId(), role, email, cancellationToken);
        TempData["Notice"] = "Đã đánh dấu tất cả thông báo là đã đọc.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.NotificationsManage)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var n = await db.Notifications.FindAsync([id], cancellationToken);
        if (n is not null)
        {
            db.Notifications.Remove(n);
            await db.SaveChangesAsync(cancellationToken);
            TempData["Notice"] = "Đã xóa thông báo.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/api/notifications/unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken = default)
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? SystemRoles.Student;
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var count = await notificationService.GetUnreadCountAsync(User.GetUserId(), role, email, cancellationToken);
        return Ok(new { unreadCount = count });
    }
}
