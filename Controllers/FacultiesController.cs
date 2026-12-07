using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute(Permission = Permissions.FacultiesManage)]
public sealed class FacultiesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search = null, CancellationToken cancellationToken = default)
    {
        var faculties = await db.Faculties
            .AsNoTracking()
            .Include(f => f.Students)
            .Include(f => f.FacultyTrainingForms)
                .ThenInclude(ft => ft.TrainingForm)
            .OrderBy(f => f.Name)
            .ToListAsync(cancellationToken);

        var trainingForms = await db.TrainingForms
            .AsNoTracking()
            .Include(t => t.Students)
            .Include(t => t.FacultyTrainingForms)
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            faculties = faculties.Where(f =>
                f.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.FacultyTrainingForms.Any(ft => ft.TrainingForm != null && ft.TrainingForm.Name.Contains(term, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        ViewBag.TrainingForms = trainingForms;
        ViewBag.Search = search;
        return View(faculties);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFaculty(string code, string name, DateTime? foundedDate, string? description, List<int>? trainingFormIds, CancellationToken cancellationToken = default)
    {
        code = code?.Trim().ToUpperInvariant() ?? string.Empty;
        name = name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ mã khoa và tên khoa.";
            return RedirectToAction(nameof(Index));
        }

        if (await db.Faculties.AnyAsync(f => f.Code.ToLower() == code.ToLower(), cancellationToken))
        {
            TempData["Error"] = "Mã khoa đã tồn tại.";
            return RedirectToAction(nameof(Index));
        }

        var faculty = new Faculty
        {
            Code = code,
            Name = name,
            FoundedDate = foundedDate ?? DateTime.Today,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
        };
        db.Faculties.Add(faculty);
        await db.SaveChangesAsync(cancellationToken);

        if (trainingFormIds is not null)
        {
            foreach (var tfId in trainingFormIds.Distinct())
            {
                db.FacultyTrainingForms.Add(new FacultyTrainingForm { FacultyId = faculty.Id, TrainingFormId = tfId });
            }
            await db.SaveChangesAsync(cancellationToken);
        }

        TempData["Notice"] = $"Đã thêm khoa {name}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFaculty(int id, CancellationToken cancellationToken = default)
    {
        var faculty = await db.Faculties.FindAsync([id], cancellationToken);
        if (faculty is not null)
        {
            db.Faculties.Remove(faculty);
            await db.SaveChangesAsync(cancellationToken);
            TempData["Notice"] = "Đã xóa khoa.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTrainingForm(string code, string name, string? description, CancellationToken cancellationToken = default)
    {
        code = code?.Trim().ToUpperInvariant() ?? string.Empty;
        name = name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Vui lòng nhập mã và tên hệ đào tạo.";
            return RedirectToAction(nameof(Index));
        }

        if (await db.TrainingForms.AnyAsync(t => t.Code.ToLower() == code.ToLower(), cancellationToken))
        {
            TempData["Error"] = "Mã hệ đào tạo đã tồn tại.";
            return RedirectToAction(nameof(Index));
        }

        db.TrainingForms.Add(new TrainingForm
        {
            Code = code,
            Name = name,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
        });
        await db.SaveChangesAsync(cancellationToken);
        TempData["Notice"] = $"Đã thêm hệ đào tạo {name}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTrainingForm(int id, CancellationToken cancellationToken = default)
    {
        var form = await db.TrainingForms.FindAsync([id], cancellationToken);
        if (form is not null)
        {
            db.TrainingForms.Remove(form);
            await db.SaveChangesAsync(cancellationToken);
            TempData["Notice"] = "Đã xóa hệ đào tạo.";
        }
        return RedirectToAction(nameof(Index));
    }
}
