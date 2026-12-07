using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Models;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;

namespace StudentManagement.Application.Services;

public sealed record ScoreBoardRow(
    int EnrollmentId,
    string SemesterLabel,
    string CourseCode,
    string CourseName,
    string? ClassCode,
    int Credits,
    IReadOnlyList<(string ComponentName, int WeightPercent, decimal? Score)> Components,
    decimal? FinalScore10,
    string LetterGrade,
    decimal? GradePoint4,
    string Status);

public sealed record ScoreBoardSummary(
    Student? Student,
    IReadOnlyList<ScoreBoardRow> Rows,
    int TotalCredits,
    int PassedCredits,
    decimal? Gpa10,
    decimal? Gpa4);

public interface ICourseRegistryService
{
    Task<OperationResult> RegisterStudentAsync(string studentEmail, int subjectClassId, CancellationToken cancellationToken = default);
    Task<OperationResult> UnregisterStudentAsync(string studentEmail, int subjectClassId, CancellationToken cancellationToken = default);
}

public interface IClassroomService
{
    Task<OperationResult> AddScoreComponentAsync(int subjectClassId, string name, int weightPercent, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteScoreComponentAsync(int componentId, CancellationToken cancellationToken = default);
    Task<OperationResult> SaveStudentComponentScoresAsync(int enrollmentId, Dictionary<int, decimal?> scores, CancellationToken cancellationToken = default);
    Task<OperationResult> AddPostAsync(int subjectClassId, int authorUserId, string content, CancellationToken cancellationToken = default);
    Task<OperationResult> AddCommentAsync(int postId, int authorUserId, string content, CancellationToken cancellationToken = default);
    Task<OperationResult> AddAbsentOrMakeupAsync(int subjectClassId, int userId, DateTime date, string type, string? reason, CancellationToken cancellationToken = default);
}

public interface IScoreBoardService
{
    Task<ScoreBoardSummary> GetScoreBoardAsync(string studentEmail, int? semesterId = null, CancellationToken cancellationToken = default);
    (string Letter, decimal Gpa4) ConvertScore(decimal score10);
}

public interface INotificationService
{
    Task<IReadOnlyList<Notification>> GetVisibleForUserAsync(int userId, string userRole, string userEmail, string? type = null, string? search = null, CancellationToken cancellationToken = default);
    Task<HashSet<int>> GetReadNotificationIdsAsync(int userId, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(int userId, string userRole, string userEmail, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(int notificationId, int userId, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(int userId, string userRole, string userEmail, CancellationToken cancellationToken = default);
    Task CreateAsync(string title, string content, string type, string? targetRole, int? subjectClassId, int? createdByUserId, CancellationToken cancellationToken = default);
    Task CreateForUserAsync(int targetUserId, string title, string content, string type, int? subjectClassId, int? createdByUserId, CancellationToken cancellationToken = default);
}

public sealed record AttendanceMarkInput(int StudentId, string Status, string? Notes);

public interface IAttendanceService
{
    Task<IReadOnlyList<AttendanceRecord>> GetForClassSessionAsync(int subjectClassId, DateTime date, int period, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetHistoryForClassAsync(int subjectClassId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetForStudentEmailAsync(string studentEmail, int? subjectClassId = null, CancellationToken cancellationToken = default);
    Task<OperationResult> SaveClassPeriodAttendanceAsync(
        int subjectClassId,
        DateTime date,
        int period,
        IReadOnlyList<AttendanceMarkInput> marks,
        int markedByUserId,
        string? teacherEmailScope = null,
        CancellationToken cancellationToken = default);
}

public interface IOtpPasswordResetService
{
    Task<(OperationResult Result, string? DevOtpCode)> RequestOtpAsync(string email, CancellationToken cancellationToken = default);
    Task<OperationResult> ResetPasswordWithOtpAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default);
}

public sealed class CourseRegistryService(ApplicationDbContext db) : ICourseRegistryService
{
    public async Task<OperationResult> RegisterStudentAsync(string studentEmail, int subjectClassId, CancellationToken cancellationToken = default)
    {
        var student = await db.Students.FirstOrDefaultAsync(s => s.Email.ToLower() == studentEmail.ToLower(), cancellationToken);
        if (student is null)
        {
            return OperationResult.Fail("Không tìm thấy hồ sơ sinh viên tương ứng với tài khoản này.");
        }

        var targetClass = await db.SubjectClasses
            .Include(sc => sc.Semester)
            .Include(sc => sc.Course)
            .Include(sc => sc.Enrollments)
            .FirstOrDefaultAsync(sc => sc.Id == subjectClassId, cancellationToken);

        if (targetClass is null)
        {
            return OperationResult.Fail("Lớp học phần không tồn tại.");
        }

        if (targetClass.Semester?.RegistrationStatus != SemesterRegistrationStatuses.Open)
        {
            return OperationResult.Fail("Học kỳ này hiện không mở đợt đăng ký học phần.");
        }

        if (targetClass.Enrollments.Count >= targetClass.MaxCapacity)
        {
            return OperationResult.Fail($"Lớp {targetClass.ClassCode} đã đủ sĩ số tối đa ({targetClass.MaxCapacity}).");
        }

        var existingCourseEnrollment = await db.Enrollments
            .AnyAsync(e => e.StudentId == student.Id && e.CourseId == targetClass.CourseId, cancellationToken);
        if (existingCourseEnrollment)
        {
            return OperationResult.Fail($"Bạn đã đăng ký môn {targetClass.Course?.CourseCode} rồi.");
        }

        var enrolledClassesInSemester = await db.Enrollments
            .Include(e => e.SubjectClass)
            .Where(e => e.StudentId == student.Id && e.SubjectClass != null && e.SubjectClass.SemesterId == targetClass.SemesterId)
            .Select(e => e.SubjectClass!)
            .ToListAsync(cancellationToken);

        var conflict = enrolledClassesInSemester.FirstOrDefault(c => c.ConflictsWith(targetClass));
        if (conflict is not null)
        {
            return OperationResult.Fail($"Trùng lịch học với lớp {conflict.ClassCode} ({conflict.ScheduleText}).");
        }

        db.Enrollments.Add(new Enrollment
        {
            StudentId = student.Id,
            CourseId = targetClass.CourseId,
            SubjectClassId = targetClass.Id,
            EnrolledAt = DateTime.UtcNow,
            Status = EnrollmentStatuses.Active,
            Notes = $"ĐKHP {targetClass.Semester?.Name} ({targetClass.Semester?.AcademicYear})"
        });
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UnregisterStudentAsync(string studentEmail, int subjectClassId, CancellationToken cancellationToken = default)
    {
        var student = await db.Students.FirstOrDefaultAsync(s => s.Email.ToLower() == studentEmail.ToLower(), cancellationToken);
        if (student is null)
        {
            return OperationResult.Fail("Không tìm thấy hồ sơ sinh viên.");
        }

        var enrollment = await db.Enrollments
            .Include(e => e.SubjectClass)
            .ThenInclude(sc => sc!.Semester)
            .FirstOrDefaultAsync(e => e.StudentId == student.Id && e.SubjectClassId == subjectClassId, cancellationToken);

        if (enrollment is null)
        {
            return OperationResult.Fail("Bạn chưa đăng ký lớp học phần này.");
        }

        if (enrollment.SubjectClass?.Semester?.RegistrationStatus != SemesterRegistrationStatuses.Open)
        {
            return OperationResult.Fail("Đợt đăng ký học phần đã đóng, không thể tự hủy đăng ký.");
        }

        db.Enrollments.Remove(enrollment);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }
}

public sealed class ClassroomService(ApplicationDbContext db, INotificationService notificationService) : IClassroomService
{
    public async Task<OperationResult> AddScoreComponentAsync(int subjectClassId, string name, int weightPercent, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult.Fail("Tên cột điểm không được để trống.");
        }

        if (weightPercent < 1 || weightPercent > 100)
        {
            return OperationResult.Fail("Trọng số phải từ 1% đến 100%.");
        }

        var existingSum = await db.ScoreComponents
            .Where(c => c.SubjectClassId == subjectClassId)
            .SumAsync(c => c.WeightPercent, cancellationToken);

        if (existingSum + weightPercent > 100)
        {
            return OperationResult.Fail($"Tổng trọng số vượt quá 100% (hiện có {existingSum}%, còn tối đa {100 - existingSum}%).");
        }

        db.ScoreComponents.Add(new ScoreComponent
        {
            SubjectClassId = subjectClassId,
            Name = name.Trim(),
            WeightPercent = weightPercent
        });
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteScoreComponentAsync(int componentId, CancellationToken cancellationToken = default)
    {
        var comp = await db.ScoreComponents.FirstOrDefaultAsync(c => c.Id == componentId, cancellationToken);
        if (comp is null)
        {
            return OperationResult.Fail("Không tìm thấy cột điểm.");
        }

        db.ScoreComponents.Remove(comp);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> SaveStudentComponentScoresAsync(int enrollmentId, Dictionary<int, decimal?> scores, CancellationToken cancellationToken = default)
    {
        var enrollment = await db.Enrollments
            .Include(e => e.ComponentScores)
            .FirstOrDefaultAsync(e => e.Id == enrollmentId, cancellationToken);

        if (enrollment is null || !enrollment.SubjectClassId.HasValue)
        {
            return OperationResult.Fail("Không tìm thấy bản ghi sinh viên trong lớp học phần.");
        }

        var components = await db.ScoreComponents
            .Where(c => c.SubjectClassId == enrollment.SubjectClassId.Value)
            .ToListAsync(cancellationToken);

        foreach (var (compId, scoreVal) in scores)
        {
            if (scoreVal.HasValue && (scoreVal.Value < 0 || scoreVal.Value > 10))
            {
                return OperationResult.Fail("Điểm thành phần phải nằm trong khoảng 0 đến 10.");
            }

            var existing = enrollment.ComponentScores.FirstOrDefault(s => s.ScoreComponentId == compId);
            if (scoreVal.HasValue)
            {
                var rounded = Math.Round(scoreVal.Value, 2);
                if (existing is null)
                {
                    db.StudentComponentScores.Add(new StudentComponentScore
                    {
                        EnrollmentId = enrollmentId,
                        ScoreComponentId = compId,
                        Score = rounded
                    });
                }
                else
                {
                    existing.Score = rounded;
                }
            }
            else if (existing is not null)
            {
                db.StudentComponentScores.Remove(existing);
            }
        }

        await db.SaveChangesAsync();

        // Recalculate weighted final score on Enrollment
        var updatedScores = await db.StudentComponentScores
            .Where(s => s.EnrollmentId == enrollmentId)
            .ToListAsync(cancellationToken);

        var totalWeightScored = 0;
        decimal weightedSum = 0;
        foreach (var comp in components)
        {
            var match = updatedScores.FirstOrDefault(s => s.ScoreComponentId == comp.Id);
            if (match is not null)
            {
                weightedSum += match.Score * comp.WeightPercent;
                totalWeightScored += comp.WeightPercent;
            }
        }

        enrollment.Score = totalWeightScored > 0 ? Math.Round(weightedSum / totalWeightScored, 2) : null;
        if (enrollment.Score.HasValue && totalWeightScored == 100 && enrollment.Status == EnrollmentStatuses.Active)
        {
            enrollment.Status = EnrollmentStatuses.Completed;
        }
        enrollment.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return OperationResult.Ok();
    }

    public async Task<OperationResult> AddPostAsync(int subjectClassId, int authorUserId, string content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return OperationResult.Fail("Nội dung bài đăng không được để trống.");
        }

        var subjectClass = await db.SubjectClasses.Include(sc => sc.Course).FirstOrDefaultAsync(sc => sc.Id == subjectClassId, cancellationToken);
        if (subjectClass is null)
        {
            return OperationResult.Fail("Lớp học phần không tồn tại.");
        }

        db.ClassPosts.Add(new ClassPost
        {
            SubjectClassId = subjectClassId,
            AuthorUserId = authorUserId,
            Content = content.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        await notificationService.CreateAsync(
            $"Bài đăng mới tại lớp {subjectClass.ClassCode}",
            content.Trim().Length > 160 ? content.Trim()[..160] + "..." : content.Trim(),
            NotificationTypes.Classroom,
            null,
            subjectClassId,
            authorUserId,
            cancellationToken);

        return OperationResult.Ok();
    }

    public async Task<OperationResult> AddCommentAsync(int postId, int authorUserId, string content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return OperationResult.Fail("Nội dung bình luận không được để trống.");
        }

        if (!await db.ClassPosts.AnyAsync(p => p.Id == postId, cancellationToken))
        {
            return OperationResult.Fail("Bài đăng không tồn tại.");
        }

        db.ClassComments.Add(new ClassComment
        {
            ClassPostId = postId,
            AuthorUserId = authorUserId,
            Content = content.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> AddAbsentOrMakeupAsync(int subjectClassId, int userId, DateTime date, string type, string? reason, CancellationToken cancellationToken = default)
    {
        var subjectClass = await db.SubjectClasses.Include(sc => sc.Course).FirstOrDefaultAsync(sc => sc.Id == subjectClassId, cancellationToken);
        if (subjectClass is null)
        {
            return OperationResult.Fail("Lớp học phần không tồn tại.");
        }

        var normalizedType = string.Equals(type, "Makeup", StringComparison.OrdinalIgnoreCase) ? "Makeup" : "Absent";
        db.AbsentCalendars.Add(new AbsentCalendar
        {
            SubjectClassId = subjectClassId,
            Date = date.Date,
            Type = normalizedType,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var label = normalizedType == "Makeup" ? "Lịch học bù" : "Thông báo nghỉ học";
        await notificationService.CreateAsync(
            $"{label} lớp {subjectClass.ClassCode} ({date:dd/MM/yyyy})",
            string.IsNullOrWhiteSpace(reason) ? $"{label} môn {subjectClass.Course?.Name} ngày {date:dd/MM/yyyy}." : reason.Trim(),
            NotificationTypes.ScheduleChange,
            null,
            subjectClassId,
            userId,
            cancellationToken);

        return OperationResult.Ok();
    }
}

public sealed class ScoreBoardService(ApplicationDbContext db) : IScoreBoardService
{
    public async Task<ScoreBoardSummary> GetScoreBoardAsync(string studentEmail, int? semesterId = null, CancellationToken cancellationToken = default)
    {
        var student = await db.Students
            .AsNoTracking()
            .Include(s => s.Faculty)
            .Include(s => s.TrainingForm)
            .FirstOrDefaultAsync(s => s.Email.ToLower() == studentEmail.ToLower(), cancellationToken);

        if (student is null)
        {
            return new ScoreBoardSummary(null, [], 0, 0, null, null);
        }

        var query = db.Enrollments
            .AsNoTracking()
            .Include(e => e.Course)
            .Include(e => e.SubjectClass)
                .ThenInclude(sc => sc!.Semester)
            .Include(e => e.SubjectClass)
                .ThenInclude(sc => sc!.ScoreComponents)
            .Include(e => e.ComponentScores)
            .Where(e => e.StudentId == student.Id);

        if (semesterId.HasValue)
        {
            query = query.Where(e => e.SubjectClass != null && e.SubjectClass.SemesterId == semesterId.Value);
        }

        var enrollments = await query.OrderByDescending(e => e.EnrolledAt).ToListAsync(cancellationToken);

        var rows = new List<ScoreBoardRow>();
        foreach (var e in enrollments)
        {
            var semLabel = e.SubjectClass?.Semester is not null
                ? $"{e.SubjectClass.Semester.Name} ({e.SubjectClass.Semester.AcademicYear})"
                : "Chung";

            var comps = (e.SubjectClass?.ScoreComponents ?? [])
                .OrderBy(c => c.Id)
                .Select(c => (
                    c.Name,
                    c.WeightPercent,
                    e.ComponentScores.FirstOrDefault(s => s.ScoreComponentId == c.Id)?.Score))
                .ToList();

            var letter = "—";
            decimal? gpa4 = null;
            if (e.Score.HasValue)
            {
                var converted = ConvertScore(e.Score.Value);
                letter = converted.Letter;
                gpa4 = converted.Gpa4;
            }

            rows.Add(new ScoreBoardRow(
                e.Id,
                semLabel,
                e.Course?.CourseCode ?? "",
                e.Course?.Name ?? "",
                e.SubjectClass?.ClassCode,
                e.Course?.Credits ?? 0,
                comps,
                e.Score,
                letter,
                gpa4,
                e.Status));
        }

        var scoredRows = rows.Where(r => r.FinalScore10.HasValue && r.Credits > 0).ToList();
        var scoredCredits = scoredRows.Sum(r => r.Credits);
        decimal? gpa10 = scoredCredits > 0
            ? Math.Round(scoredRows.Sum(r => r.FinalScore10!.Value * r.Credits) / scoredCredits, 2)
            : null;
        decimal? gpa4Avg = scoredCredits > 0
            ? Math.Round(scoredRows.Sum(r => r.GradePoint4!.Value * r.Credits) / scoredCredits, 2)
            : null;

        var totalCredits = rows.Sum(r => r.Credits);
        var passedCredits = scoredRows.Where(r => r.FinalScore10!.Value >= 5.0m).Sum(r => r.Credits);

        return new ScoreBoardSummary(student, rows, totalCredits, passedCredits, gpa10, gpa4Avg);
    }

    public (string Letter, decimal Gpa4) ConvertScore(decimal score10) => score10 switch
    {
        >= 8.5m => ("A", 4.0m),
        >= 8.0m => ("B+", 3.5m),
        >= 7.0m => ("B", 3.0m),
        >= 6.5m => ("C+", 2.5m),
        >= 5.5m => ("C", 2.0m),
        >= 5.0m => ("D+", 1.5m),
        >= 4.0m => ("D", 1.0m),
        _ => ("F", 0.0m)
    };
}

public sealed class NotificationService(ApplicationDbContext db) : INotificationService
{
    public async Task<IReadOnlyList<Notification>> GetVisibleForUserAsync(int userId, string userRole, string userEmail, string? type = null, string? search = null, CancellationToken cancellationToken = default)
    {
        var isAdmin = string.Equals(userRole, SystemRoles.Admin, StringComparison.OrdinalIgnoreCase);

        var myClassIds = new HashSet<int>();
        if (!isAdmin)
        {
            var studentClassIds = await db.Enrollments
                .Where(e => e.SubjectClassId != null && e.Student != null && e.Student.Email.ToLower() == userEmail.ToLower())
                .Select(e => e.SubjectClassId!.Value)
                .ToListAsync(cancellationToken);
            foreach (var id in studentClassIds) myClassIds.Add(id);

            var instructorClassIds = await db.SubjectClasses
                .Where(sc => sc.Instructor != null && sc.Instructor.Email.ToLower() == userEmail.ToLower())
                .Select(sc => sc.Id)
                .ToListAsync(cancellationToken);
            foreach (var id in instructorClassIds) myClassIds.Add(id);
        }

        var all = await db.Notifications
            .AsNoTracking()
            .Include(n => n.SubjectClass)
            .Include(n => n.CreatedBy)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);

        IEnumerable<Notification> filtered = all;
        if (isAdmin)
        {
            // Admin sees all school/class notifications plus direct notifications addressed to themselves
            filtered = filtered.Where(n => !n.TargetUserId.HasValue || n.TargetUserId.Value == userId);
        }
        else
        {
            filtered = filtered.Where(n =>
                (n.TargetUserId.HasValue && n.TargetUserId.Value == userId) ||
                (!n.TargetUserId.HasValue && n.SubjectClassId == null && (string.IsNullOrWhiteSpace(n.TargetRole) || string.Equals(n.TargetRole, userRole, StringComparison.OrdinalIgnoreCase))) ||
                (!n.TargetUserId.HasValue && n.SubjectClassId.HasValue && myClassIds.Contains(n.SubjectClassId.Value)));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            filtered = filtered.Where(n => string.Equals(n.Type, type, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(n =>
                n.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                n.Content.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return filtered.ToList();
    }

    public async Task<HashSet<int>> GetReadNotificationIdsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var ids = await db.NotificationReads
            .Where(nr => nr.UserId == userId)
            .Select(nr => nr.NotificationId)
            .ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

    public async Task<int> GetUnreadCountAsync(int userId, string userRole, string userEmail, CancellationToken cancellationToken = default)
    {
        var visible = await GetVisibleForUserAsync(userId, userRole, userEmail, cancellationToken: cancellationToken);
        var readIds = await GetReadNotificationIdsAsync(userId, cancellationToken);
        return visible.Count(n => !readIds.Contains(n.Id));
    }

    public async Task MarkAsReadAsync(int notificationId, int userId, CancellationToken cancellationToken = default)
    {
        if (!await db.NotificationReads.AnyAsync(nr => nr.NotificationId == notificationId && nr.UserId == userId, cancellationToken))
        {
            db.NotificationReads.Add(new NotificationRead
            {
                NotificationId = notificationId,
                UserId = userId,
                ReadAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
    }

    public async Task MarkAllAsReadAsync(int userId, string userRole, string userEmail, CancellationToken cancellationToken = default)
    {
        var visible = await GetVisibleForUserAsync(userId, userRole, userEmail, cancellationToken: cancellationToken);
        var readIds = await GetReadNotificationIdsAsync(userId, cancellationToken);
        var unread = visible.Where(n => !readIds.Contains(n.Id)).ToList();
        foreach (var n in unread)
        {
            db.NotificationReads.Add(new NotificationRead
            {
                NotificationId = n.Id,
                UserId = userId,
                ReadAt = DateTime.UtcNow
            });
        }
        if (unread.Count > 0)
        {
            await db.SaveChangesAsync();
        }
    }

    public async Task CreateAsync(string title, string content, string type, string? targetRole, int? subjectClassId, int? createdByUserId, CancellationToken cancellationToken = default)
    {
        db.Notifications.Add(new Notification
        {
            Title = title.Trim(),
            Content = content.Trim(),
            Type = string.IsNullOrWhiteSpace(type) ? NotificationTypes.General : type.Trim(),
            TargetRole = string.IsNullOrWhiteSpace(targetRole) ? null : targetRole.Trim(),
            SubjectClassId = subjectClassId,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    public async Task CreateForUserAsync(int targetUserId, string title, string content, string type, int? subjectClassId, int? createdByUserId, CancellationToken cancellationToken = default)
    {
        db.Notifications.Add(new Notification
        {
            Title = title.Trim(),
            Content = content.Trim(),
            Type = string.IsNullOrWhiteSpace(type) ? NotificationTypes.Attendance : type.Trim(),
            TargetUserId = targetUserId,
            SubjectClassId = subjectClassId,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }
}

public sealed class AttendanceService(ApplicationDbContext db, INotificationService notificationService) : IAttendanceService
{
    public async Task<IReadOnlyList<AttendanceRecord>> GetForClassSessionAsync(int subjectClassId, DateTime date, int period, CancellationToken cancellationToken = default) =>
        await db.AttendanceRecords
            .AsNoTracking()
            .Include(a => a.Student)
            .Include(a => a.MarkedBy)
            .Where(a => a.SubjectClassId == subjectClassId && a.Date == date.Date && a.Period == period)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AttendanceRecord>> GetHistoryForClassAsync(int subjectClassId, CancellationToken cancellationToken = default) =>
        await db.AttendanceRecords
            .AsNoTracking()
            .Include(a => a.Student)
            .Include(a => a.MarkedBy)
            .Where(a => a.SubjectClassId == subjectClassId)
            .OrderByDescending(a => a.Date)
            .ThenByDescending(a => a.Period)
            .ThenBy(a => a.Student!.StudentCode)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AttendanceRecord>> GetForStudentEmailAsync(string studentEmail, int? subjectClassId = null, CancellationToken cancellationToken = default)
    {
        var query = db.AttendanceRecords
            .AsNoTracking()
            .Include(a => a.SubjectClass)
                .ThenInclude(sc => sc!.Course)
            .Include(a => a.MarkedBy)
            .Include(a => a.Student)
            .Where(a => a.Student != null && a.Student.Email.ToLower() == studentEmail.ToLower());

        if (subjectClassId.HasValue)
        {
            query = query.Where(a => a.SubjectClassId == subjectClassId.Value);
        }

        return await query
            .OrderByDescending(a => a.Date)
            .ThenByDescending(a => a.Period)
            .ToListAsync(cancellationToken);
    }

    public async Task<OperationResult> SaveClassPeriodAttendanceAsync(
        int subjectClassId,
        DateTime date,
        int period,
        IReadOnlyList<AttendanceMarkInput> marks,
        int markedByUserId,
        string? teacherEmailScope = null,
        CancellationToken cancellationToken = default)
    {
        var sc = await db.SubjectClasses
            .Include(c => c.Course)
            .Include(c => c.Instructor)
            .FirstOrDefaultAsync(c => c.Id == subjectClassId, cancellationToken);

        if (sc is null)
        {
            return OperationResult.Fail("Lớp học phần không tồn tại.");
        }

        if (!string.IsNullOrWhiteSpace(teacherEmailScope) &&
            !string.Equals(sc.Instructor?.Email, teacherEmailScope, StringComparison.OrdinalIgnoreCase))
        {
            return OperationResult.Fail("Bạn chỉ có quyền điểm danh cho các lớp học phần do mình phụ trách.");
        }

        if (period < 1 || period > 10)
        {
            return OperationResult.Fail("Tiết điểm danh phải từ Tiết 1 đến Tiết 10.");
        }

        if (marks.Count == 0)
        {
            return OperationResult.Fail("Chưa có sinh viên nào để điểm danh.");
        }

        var targetDate = date.Date;
        var slot = ClassPeriodSchedule.GetSlot(period);

        var existingRecords = await db.AttendanceRecords
            .Where(a => a.SubjectClassId == subjectClassId && a.Date == targetDate && a.Period == period)
            .ToListAsync(cancellationToken);

        var studentIds = marks.Select(m => m.StudentId).Distinct().ToList();
        var studentsById = await db.Students
            .Where(s => studentIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        var studentEmails = studentsById.Values.Select(s => s.Email.ToLowerInvariant()).Distinct().ToList();
        var usersByEmail = await db.Users
            .Where(u => studentEmails.Contains(u.Email.ToLower()))
            .ToDictionaryAsync(u => u.Email.ToLower(), cancellationToken);

        foreach (var mark in marks)
        {
            if (!studentsById.TryGetValue(mark.StudentId, out var student))
            {
                continue;
            }

            var status = AttendanceStatuses.Normalize(mark.Status);
            var notes = string.IsNullOrWhiteSpace(mark.Notes) ? null : mark.Notes.Trim();

            var existing = existingRecords.FirstOrDefault(r => r.StudentId == mark.StudentId);
            if (existing is null)
            {
                db.AttendanceRecords.Add(new AttendanceRecord
                {
                    SubjectClassId = subjectClassId,
                    StudentId = mark.StudentId,
                    Date = targetDate,
                    Period = period,
                    Status = status,
                    Notes = notes,
                    MarkedByUserId = markedByUserId,
                    MarkedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.Status = status;
                existing.Notes = notes;
                existing.MarkedByUserId = markedByUserId;
                existing.MarkedAt = DateTime.UtcNow;
            }

            // Send targeted notification directly to that student's account
            if (usersByEmail.TryGetValue(student.Email.ToLowerInvariant(), out var studentUser))
            {
                var statusLabel = AttendanceStatuses.GetLabel(status);
                var title = $"Điểm danh {sc.ClassCode} · Tiết {period} ({targetDate:dd/MM/yyyy}): {statusLabel}";
                var content = $"Môn {sc.Course?.Name} ({sc.ClassCode}) — Tiết {period} ({slot.Range}) ngày {targetDate:dd/MM/yyyy}: Bạn đã được điểm danh [{statusLabel}]."
                              + (string.IsNullOrWhiteSpace(notes) ? "" : $" Ghi chú: {notes}");

                await notificationService.CreateForUserAsync(
                    studentUser.Id,
                    title,
                    content,
                    NotificationTypes.Attendance,
                    subjectClassId,
                    markedByUserId,
                    cancellationToken);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return OperationResult.Ok();
    }
}

public sealed class OtpPasswordResetService(ApplicationDbContext db, IPasswordService passwordService) : IOtpPasswordResetService
{
    public async Task<(OperationResult Result, string? DevOtpCode)> RequestOtpAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized, cancellationToken);
        if (user is null)
        {
            return (OperationResult.Fail("Không tìm thấy tài khoản nào với email này."), null);
        }

        // Invalidate previous active OTPs for this email
        var oldOtps = await db.PasswordResetOtps
            .Where(o => o.Email == normalized && !o.IsUsed)
            .ToListAsync(cancellationToken);
        foreach (var o in oldOtps) o.IsUsed = true;

        var code = Random.Shared.Next(100000, 999999).ToString();
        db.PasswordResetOtps.Add(new PasswordResetOtp
        {
            Email = normalized,
            Code = code,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10),
            IsUsed = false,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        return (OperationResult.Ok(), code);
    }

    public async Task<OperationResult> ResetPasswordWithOtpAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            return OperationResult.Fail("Mật khẩu mới phải có tối thiểu 6 ký tự.");
        }

        var otp = await db.PasswordResetOtps
            .Where(o => o.Email == normalized && o.Code == code.Trim() && !o.IsUsed)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (otp is null || otp.ExpiresAt < DateTime.UtcNow)
        {
            return OperationResult.Fail("Mã OTP không hợp lệ hoặc đã hết hạn.");
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized, cancellationToken);
        if (user is null)
        {
            return OperationResult.Fail("Tài khoản không tồn tại.");
        }

        user.PasswordHash = passwordService.HashPassword(user, newPassword);
        otp.IsUsed = true;
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }
}
