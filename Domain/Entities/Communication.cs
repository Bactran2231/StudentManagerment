using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Domain.Entities;

public static class NotificationTypes
{
    public const string General = "General";
    public const string Academic = "Academic";
    public const string ScheduleChange = "ScheduleChange";
    public const string Classroom = "Classroom";
    public const string Attendance = "Attendance";

    public static readonly IReadOnlyList<(string Value, string Label)> All =
    [
        (General, "Thông báo chung"),
        (Academic, "Học vụ & ĐKHP"),
        (ScheduleChange, "Báo nghỉ / Học bù"),
        (Classroom, "Lớp học phần"),
        (Attendance, "Điểm danh")
    ];

    public static string GetLabel(string? type) =>
        All.FirstOrDefault(t => string.Equals(t.Value, type, StringComparison.OrdinalIgnoreCase)).Label ?? "Thông báo chung";
}

public sealed class Notification
{
    public int Id { get; set; }

    [Required, StringLength(180)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Content { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string Type { get; set; } = NotificationTypes.General;

    // Null/Empty = Tất cả; hoặc "Student", "Teacher", "Admin"
    [StringLength(50)]
    public string? TargetRole { get; set; }

    // Khi khác null: thông báo riêng gửi trực tiếp cho đúng 1 người dùng (VD: thông báo điểm danh sinh viên)
    public int? TargetUserId { get; set; }
    public User? TargetUser { get; set; }

    public int? SubjectClassId { get; set; }
    public SubjectClass? SubjectClass { get; set; }

    public int? CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<NotificationRead> Reads { get; set; } = new List<NotificationRead>();
}

public sealed class NotificationRead
{
    public int Id { get; set; }

    public int NotificationId { get; set; }
    public Notification? Notification { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTime ReadAt { get; set; } = DateTime.UtcNow;
}

public sealed class PasswordResetOtp
{
    public int Id { get; set; }

    [Required, EmailAddress, StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string Code { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
