using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Domain.Entities;

public sealed class Enrollment
{
    public int Id { get; set; }

    [Required]
    public int StudentId { get; set; }

    public Student? Student { get; set; }

    [Required]
    public int CourseId { get; set; }

    public Course? Course { get; set; }

    public int? SubjectClassId { get; set; }
    public SubjectClass? SubjectClass { get; set; }

    public ICollection<StudentComponentScore> ComponentScores { get; set; } = new List<StudentComponentScore>();

    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

    [Range(0, 10, ErrorMessage = "Điểm phải nằm trong khoảng từ 0 đến 10.")]
    public decimal? Score { get; set; }

    [Required, StringLength(30)]
    public string Status { get; set; } = "Active";

    public DateTime? UpdatedAt { get; set; }

    [StringLength(200)]
    public string? Notes { get; set; }
}

