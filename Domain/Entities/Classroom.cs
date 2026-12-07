using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Domain.Entities;

public sealed class ClassPost
{
    public int Id { get; set; }

    public int SubjectClassId { get; set; }
    public SubjectClass? SubjectClass { get; set; }

    public int AuthorUserId { get; set; }
    public User? Author { get; set; }

    [Required, StringLength(2000)]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<ClassComment> Comments { get; set; } = new List<ClassComment>();
}

public sealed class ClassComment
{
    public int Id { get; set; }

    public int ClassPostId { get; set; }
    public ClassPost? ClassPost { get; set; }

    public int AuthorUserId { get; set; }
    public User? Author { get; set; }

    [Required, StringLength(1000)]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class AbsentCalendar
{
    public int Id { get; set; }

    public int SubjectClassId { get; set; }
    public SubjectClass? SubjectClass { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    // "Absent" = Báo nghỉ, "Makeup" = Học bù
    [Required, StringLength(20)]
    public string Type { get; set; } = "Absent";

    [StringLength(300)]
    public string? Reason { get; set; }

    public int CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ClassDocument
{
    public int Id { get; set; }

    public int SubjectClassId { get; set; }
    public SubjectClass? SubjectClass { get; set; }

    [Required, StringLength(100)]
    public string FolderName { get; set; } = "Tài liệu chung";

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(260)]
    public string FileName { get; set; } = string.Empty;

    [Required, StringLength(400)]
    public string StoredPath { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public int UploadedByUserId { get; set; }
    public User? UploadedBy { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ScoreComponent
{
    public int Id { get; set; }

    public int SubjectClassId { get; set; }
    public SubjectClass? SubjectClass { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 100)]
    public int WeightPercent { get; set; } = 20;

    public ICollection<StudentComponentScore> StudentScores { get; set; } = new List<StudentComponentScore>();
}

public sealed class StudentComponentScore
{
    public int Id { get; set; }

    public int EnrollmentId { get; set; }
    public Enrollment? Enrollment { get; set; }

    public int ScoreComponentId { get; set; }
    public ScoreComponent? ScoreComponent { get; set; }

    [Range(0, 10)]
    public decimal Score { get; set; }
}

public static class AttendanceStatuses
{
    public const string Present = "Present";
    public const string Late = "Late";
    public const string Absent = "Absent";
    public const string Excused = "Excused";

    public static readonly IReadOnlyList<(string Value, string Label)> All =
    [
        (Present, "Có mặt"),
        (Late, "Đi muộn"),
        (Absent, "Vắng mặt"),
        (Excused, "Có phép")
    ];

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) &&
        All.Any(s => string.Equals(s.Value, status.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string? status) =>
        All.FirstOrDefault(s => string.Equals(s.Value, status?.Trim(), StringComparison.OrdinalIgnoreCase)).Value
        ?? Present;

    public static string GetLabel(string? status) =>
        All.FirstOrDefault(s => string.Equals(s.Value, status?.Trim(), StringComparison.OrdinalIgnoreCase)).Label
        ?? "Có mặt";
}

public sealed class AttendanceRecord
{
    public int Id { get; set; }

    public int SubjectClassId { get; set; }
    public SubjectClass? SubjectClass { get; set; }

    public int StudentId { get; set; }
    public Student? Student { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    // Mỗi tiết (1..10) là một lần điểm danh riêng biệt
    [Range(1, 10)]
    public int Period { get; set; } = 1;

    [Required, StringLength(20)]
    public string Status { get; set; } = AttendanceStatuses.Present;

    [StringLength(200)]
    public string? Notes { get; set; }

    public int MarkedByUserId { get; set; }
    public User? MarkedBy { get; set; }

    public DateTime MarkedAt { get; set; } = DateTime.UtcNow;
}
