using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute]
public sealed class SubjectClassesController(
    ApplicationDbContext db,
    IClassroomService classroomService,
    IWebHostEnvironment env) : Controller
{
    public async Task<IActionResult> Index(int? semesterId = null, string? search = null, CancellationToken cancellationToken = default)
    {
        var semesters = await db.Semesters.AsNoTracking().OrderByDescending(s => s.StartDate).ToListAsync(cancellationToken);
        var activeSemesterId = semesterId ?? semesters.FirstOrDefault()?.Id;

        var query = db.SubjectClasses
            .AsNoTracking()
            .Include(sc => sc.Course)
            .Include(sc => sc.Semester)
            .Include(sc => sc.Instructor)
            .Include(sc => sc.TrainingForm)
            .Include(sc => sc.Enrollments)
            .AsQueryable();

        if (activeSemesterId.HasValue)
        {
            query = query.Where(sc => sc.SemesterId == activeSemesterId.Value);
        }

        var classes = await query.OrderBy(sc => sc.ClassCode).ToListAsync(cancellationToken);

        var isStudent = User.IsInRole(SystemRoles.Student) && !User.IsInRole(SystemRoles.Admin);
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        if (isStudent)
        {
            var myStudentId = await db.Students
                .Where(s => s.Email.ToLower() == email.ToLower())
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            classes = myStudentId.HasValue
                ? classes.Where(c => c.Enrollments.Any(e => e.StudentId == myStudentId.Value)).ToList()
                : [];
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            classes = classes.Where(c =>
                c.ClassCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (c.Course?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Instructor?.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        ViewBag.Semesters = semesters;
        ViewBag.SelectedSemesterId = activeSemesterId;
        ViewBag.Search = search;
        ViewBag.Courses = new SelectList(await db.Courses.AsNoTracking().OrderBy(c => c.CourseCode).ToListAsync(cancellationToken), nameof(Course.Id), nameof(Course.Name));
        ViewBag.Instructors = new SelectList(await db.Instructors.AsNoTracking().OrderBy(i => i.FullName).ToListAsync(cancellationToken), nameof(Instructor.Id), nameof(Instructor.FullName));
        ViewBag.TrainingForms = new SelectList(await db.TrainingForms.AsNoTracking().OrderBy(t => t.Name).ToListAsync(cancellationToken), nameof(TrainingForm.Id), nameof(TrainingForm.Name));
        return View(classes);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.SemestersManage)]
    public async Task<IActionResult> CreateSemester(string name, string academicYear, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(academicYear))
        {
            TempData["Error"] = "Vui lòng nhập tên học kỳ và năm học.";
            return RedirectToAction(nameof(Index));
        }

        var sem = new Semester
        {
            Name = name.Trim(),
            AcademicYear = academicYear.Trim(),
            RegistrationStatus = SemesterRegistrationStatuses.NotOpen,
            StartDate = startDate ?? DateTime.Today,
            EndDate = endDate ?? DateTime.Today.AddMonths(4)
        };
        db.Semesters.Add(sem);
        await db.SaveChangesAsync(cancellationToken);
        TempData["Notice"] = $"Đã tạo {sem.Name} ({sem.AcademicYear}).";
        return RedirectToAction(nameof(Index), new { semesterId = sem.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.SemestersManage)]
    public async Task<IActionResult> UpdateSemesterStatus(int id, string status, CancellationToken cancellationToken = default)
    {
        var sem = await db.Semesters.FindAsync([id], cancellationToken);
        if (sem is null) return NotFound();

        sem.RegistrationStatus = SemesterRegistrationStatuses.All.Any(s => s.Value == status)
            ? status
            : SemesterRegistrationStatuses.NotOpen;
        await db.SaveChangesAsync(cancellationToken);
        TempData["Notice"] = $"Đã cập nhật trạng thái {sem.Name}: {SemesterRegistrationStatuses.GetLabel(sem.RegistrationStatus)}.";
        return RedirectToAction(nameof(Index), new { semesterId = id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.ClassesManage)]
    public async Task<IActionResult> CreateClass(SubjectClass model, CancellationToken cancellationToken = default)
    {
        model.ClassCode = model.ClassCode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(model.ClassCode))
        {
            TempData["Error"] = "Vui lòng nhập mã lớp học phần.";
            return RedirectToAction(nameof(Index), new { semesterId = model.SemesterId });
        }

        if (await db.SubjectClasses.AnyAsync(sc => sc.ClassCode.ToLower() == model.ClassCode.ToLower(), cancellationToken))
        {
            TempData["Error"] = "Mã lớp học phần đã tồn tại.";
            return RedirectToAction(nameof(Index), new { semesterId = model.SemesterId });
        }

        model.Room = string.IsNullOrWhiteSpace(model.Room) ? "A101" : model.Room.Trim();
        db.SubjectClasses.Add(model);
        await db.SaveChangesAsync(cancellationToken);

        // Seed default weighted score components
        db.ScoreComponents.AddRange(
            new ScoreComponent { SubjectClassId = model.Id, Name = "Chuyên cần", WeightPercent = 10 },
            new ScoreComponent { SubjectClassId = model.Id, Name = "Quá trình", WeightPercent = 20 },
            new ScoreComponent { SubjectClassId = model.Id, Name = "Giữa kỳ", WeightPercent = 20 },
            new ScoreComponent { SubjectClassId = model.Id, Name = "Cuối kỳ", WeightPercent = 50 });
        await db.SaveChangesAsync(cancellationToken);

        TempData["Notice"] = $"Đã tạo lớp học phần {model.ClassCode}.";
        return RedirectToAction(nameof(Index), new { semesterId = model.SemesterId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ProtectedRoute(Permission = Permissions.ClassesManage)]
    public async Task<IActionResult> DeleteClass(int id, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.FindAsync([id], cancellationToken);
        if (sc is not null)
        {
            var semId = sc.SemesterId;
            db.SubjectClasses.Remove(sc);
            await db.SaveChangesAsync(cancellationToken);
            TempData["Notice"] = "Đã xóa lớp học phần.";
            return RedirectToAction(nameof(Index), new { semesterId = semId });
        }
        return RedirectToAction(nameof(Index));
    }

    // --- CLASSROOM HUB (4 Tabs: Feed, Absent/Makeup, Documents, Grades) ---
    public async Task<IActionResult> Details(int id, string tab = "feed", CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses
            .Include(c => c.Course)
            .Include(c => c.Semester)
            .Include(c => c.Instructor)
            .Include(c => c.TrainingForm)
            .Include(c => c.ScoreComponents.OrderBy(comp => comp.Id))
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.ComponentScores)
            .Include(c => c.Posts.OrderByDescending(p => p.CreatedAt))
                .ThenInclude(p => p.Author)
            .Include(c => c.Posts)
                .ThenInclude(p => p.Comments.OrderBy(cm => cm.CreatedAt))
                    .ThenInclude(cm => cm.Author)
            .Include(c => c.AbsentCalendars.OrderByDescending(a => a.Date))
            .Include(c => c.Documents.OrderBy(d => d.FolderName).ThenByDescending(d => d.UploadedAt))
                .ThenInclude(d => d.UploadedBy)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (sc is null) return NotFound();

        ViewBag.ActiveTab = tab;
        ViewBag.CanManageClass = CanManageOrTeachClass(sc);
        return View(sc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPost(int id, string content, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sc is null) return NotFound();
        if (!CanManageOrTeachClass(sc))
        {
            TempData["Error"] = "Chỉ giảng viên phụ trách hoặc Admin mới được đăng bài lên bảng tin lớp.";
            return RedirectToAction(nameof(Details), new { id, tab = "feed" });
        }

        var result = await classroomService.AddPostAsync(id, User.GetUserId(), content, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded ? "Đã đăng bài viết mới và gửi thông báo tới lớp." : result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id, tab = "feed" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int id, int postId, string content, CancellationToken cancellationToken = default)
    {
        var result = await classroomService.AddCommentAsync(postId, User.GetUserId(), content, cancellationToken);
        if (!result.Succeeded) TempData["Error"] = result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id, tab = "feed" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePost(int id, int postId, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sc is null || !CanManageOrTeachClass(sc)) return Forbid();

        var post = await db.ClassPosts.FindAsync([postId], cancellationToken);
        if (post is not null)
        {
            db.ClassPosts.Remove(post);
            await db.SaveChangesAsync(cancellationToken);
            TempData["Notice"] = "Đã xóa bài đăng.";
        }
        return RedirectToAction(nameof(Details), new { id, tab = "feed" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAbsentOrMakeup(int id, DateTime date, string type, string? reason, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sc is null) return NotFound();
        if (!CanManageOrTeachClass(sc)) return Forbid();

        var result = await classroomService.AddAbsentOrMakeupAsync(id, User.GetUserId(), date, type, reason, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded ? "Đã cập nhật lịch nghỉ/bù và phát thông báo." : result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id, tab = "schedule" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAbsentOrMakeup(int id, int itemId, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sc is null || !CanManageOrTeachClass(sc)) return Forbid();

        var item = await db.AbsentCalendars.FindAsync([itemId], cancellationToken);
        if (item is not null)
        {
            db.AbsentCalendars.Remove(item);
            await db.SaveChangesAsync(cancellationToken);
            TempData["Notice"] = "Đã xóa lịch nghỉ/bù.";
        }
        return RedirectToAction(nameof(Details), new { id, tab = "schedule" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(25_000_000)]
    public async Task<IActionResult> UploadDocument(int id, string folderName, string title, IFormFile? file, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sc is null) return NotFound();
        if (!CanManageOrTeachClass(sc)) return Forbid();

        if (file is null || file.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn tệp tài liệu để tải lên.";
            return RedirectToAction(nameof(Details), new { id, tab = "docs" });
        }

        var safeFileName = Path.GetFileName(file.FileName);
        var uniqueName = $"{Guid.NewGuid():N}_{safeFileName}";
        var relDir = Path.Combine("uploads", "classes", id.ToString());
        var absDir = Path.Combine(env.WebRootPath, relDir);
        Directory.CreateDirectory(absDir);

        var absPath = Path.Combine(absDir, uniqueName);
        await using (var stream = new FileStream(absPath, FileMode.Create))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        db.ClassDocuments.Add(new ClassDocument
        {
            SubjectClassId = id,
            FolderName = string.IsNullOrWhiteSpace(folderName) ? "Tài liệu chung" : folderName.Trim(),
            Title = string.IsNullOrWhiteSpace(title) ? safeFileName : title.Trim(),
            FileName = safeFileName,
            StoredPath = "/" + Path.Combine(relDir, uniqueName).Replace('\\', '/'),
            FileSizeBytes = file.Length,
            UploadedByUserId = User.GetUserId(),
            UploadedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        TempData["Notice"] = $"Đã tải lên tài liệu \"{safeFileName}\".";
        return RedirectToAction(nameof(Details), new { id, tab = "docs" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDocument(int id, int docId, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sc is null || !CanManageOrTeachClass(sc)) return Forbid();

        var doc = await db.ClassDocuments.FindAsync([docId], cancellationToken);
        if (doc is not null)
        {
            var absPath = Path.Combine(env.WebRootPath, doc.StoredPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(absPath))
            {
                System.IO.File.Delete(absPath);
            }
            db.ClassDocuments.Remove(doc);
            await db.SaveChangesAsync(cancellationToken);
            TempData["Notice"] = "Đã xóa tài liệu.";
        }
        return RedirectToAction(nameof(Details), new { id, tab = "docs" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddScoreComponent(int id, string name, int weightPercent, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sc is null || !CanManageOrTeachClass(sc)) return Forbid();

        var result = await classroomService.AddScoreComponentAsync(id, name, weightPercent, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded ? "Đã thêm cột điểm thành phần." : result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id, tab = "grades" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteScoreComponent(int id, int componentId, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sc is null || !CanManageOrTeachClass(sc)) return Forbid();

        var result = await classroomService.DeleteScoreComponentAsync(componentId, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded ? "Đã xóa cột điểm." : result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id, tab = "grades" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveStudentGrades(int id, int enrollmentId, IFormCollection form, CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sc is null || !CanManageOrTeachClass(sc)) return Forbid();

        var scores = new Dictionary<int, decimal?>();
        foreach (var key in form.Keys.Where(k => k.StartsWith("comp_")))
        {
            if (int.TryParse(key[5..], out var compId))
            {
                var raw = form[key].ToString().Trim();
                if (string.IsNullOrEmpty(raw))
                {
                    scores[compId] = null;
                }
                else if (decimal.TryParse(raw, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                {
                    scores[compId] = parsed;
                }
            }
        }

        var result = await classroomService.SaveStudentComponentScoresAsync(enrollmentId, scores, cancellationToken);
        TempData[result.Succeeded ? "Notice" : "Error"] = result.Succeeded ? "Đã lưu điểm thành phần và tự động tính điểm tổng kết." : result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id, tab = "grades" });
    }

    private bool CanManageOrTeachClass(SubjectClass sc)
    {
        if (User.HasPermission(Permissions.ClassesManage)) return true;
        var email = User.FindFirstValue(ClaimTypes.Email);
        return !string.IsNullOrWhiteSpace(email) &&
               string.Equals(sc.Instructor?.Email, email, StringComparison.OrdinalIgnoreCase);
    }
}
