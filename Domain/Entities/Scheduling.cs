using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Domain.Entities;

public static class SemesterRegistrationStatuses
{
    public const string NotOpen = "NotOpen";
    public const string Open = "Open";
    public const string Closed = "Closed";

    public static readonly IReadOnlyList<(string Value, string Label)> All =
    [
        (NotOpen, "Chưa mở ĐKHP"),
        (Open, "Đang mở ĐKHP"),
        (Closed, "Đã đóng ĐKHP")
    ];

    public static string GetLabel(string? status) =>
        All.FirstOrDefault(s => string.Equals(s.Value, status, StringComparison.OrdinalIgnoreCase)).Label ?? "Chưa mở ĐKHP";
}

public sealed class Semester
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string AcademicYear { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string RegistrationStatus { get; set; } = SemesterRegistrationStatuses.NotOpen;

    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(4);

    public ICollection<SubjectClass> SubjectClasses { get; set; } = new List<SubjectClass>();
}

public sealed class SubjectClass
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string ClassCode { get; set; } = string.Empty;

    public int CourseId { get; set; }
    public Course? Course { get; set; }

    public int SemesterId { get; set; }
    public Semester? Semester { get; set; }

    public int? InstructorId { get; set; }
    public Instructor? Instructor { get; set; }

    public int? TrainingFormId { get; set; }
    public TrainingForm? TrainingForm { get; set; }

    [Range(1, 500)]
    public int MaxCapacity { get; set; } = 60;

    // 2 = Thứ 2 ... 7 = Thứ 7
    [Range(2, 7)]
    public int DayOfWeek { get; set; } = 2;

    // Tiết bắt đầu: 1..10
    [Range(1, 10)]
    public int StartPeriod { get; set; } = 1;

    // Số tiết liên tiếp: 1..5
    [Range(1, 5)]
    public int PeriodCount { get; set; } = 3;

    [StringLength(40)]
    public string Room { get; set; } = "A101";

    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(4);

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<ScoreComponent> ScoreComponents { get; set; } = new List<ScoreComponent>();
    public ICollection<ClassPost> Posts { get; set; } = new List<ClassPost>();
    public ICollection<AbsentCalendar> AbsentCalendars { get; set; } = new List<AbsentCalendar>();
    public ICollection<ClassDocument> Documents { get; set; } = new List<ClassDocument>();

    public int EndPeriod => Math.Min(10, StartPeriod + PeriodCount - 1);

    public string TimeRangeText => ClassPeriodSchedule.GetRangeText(StartPeriod, EndPeriod);

    public string ScheduleText => $"Thứ {DayOfWeek} · Tiết {StartPeriod}-{EndPeriod} ({TimeRangeText}) · Phòng {Room}";

    public bool ConflictsWith(SubjectClass other)
    {
        if (SemesterId != other.SemesterId || DayOfWeek != other.DayOfWeek)
        {
            return false;
        }

        return StartPeriod <= other.EndPeriod && other.StartPeriod <= EndPeriod;
    }
}

public static class ClassPeriodSchedule
{
    public sealed record PeriodSlot(int Period, string Session, string StartTime, string EndTime)
    {
        public string Range => $"{StartTime} - {EndTime}";
    }

    public static readonly IReadOnlyList<PeriodSlot> All =
    [
        new(1, "Buổi Sáng", "07:00", "07:50"),
        new(2, "Buổi Sáng", "07:55", "08:45"),
        new(3, "Buổi Sáng", "09:00", "09:50"),
        new(4, "Buổi Sáng", "09:55", "10:45"),
        new(5, "Buổi Chiều", "13:00", "13:50"),
        new(6, "Buổi Chiều", "13:55", "14:45"),
        new(7, "Buổi Chiều", "15:00", "15:50"),
        new(8, "Buổi Chiều", "15:55", "16:45"),
        new(9, "Buổi Tối", "18:45", "19:35"),
        new(10, "Buổi Tối", "19:45", "20:35")
    ];

    public static PeriodSlot GetSlot(int period) =>
        All.FirstOrDefault(p => p.Period == Math.Clamp(period, 1, 10)) ?? All[0];

    public static string GetRangeText(int startPeriod, int endPeriod)
    {
        var start = GetSlot(startPeriod);
        var end = GetSlot(endPeriod);
        return $"{start.StartTime} - {end.EndTime}";
    }
}
