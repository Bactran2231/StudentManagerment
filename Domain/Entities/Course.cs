using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Domain.Entities;

public sealed class Course
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string CourseCode { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 12)]
    public int Credits { get; set; } = 3;

    public int? InstructorId { get; set; }

    public Instructor? Instructor { get; set; }
}