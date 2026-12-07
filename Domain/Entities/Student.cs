using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Domain.Entities;

public sealed class Student
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string StudentCode { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    public string? PhoneNumber { get; set; }

    public DateTime EnrolledOn { get; set; } = DateTime.Today;

    public int? FacultyId { get; set; }
    public Faculty? Faculty { get; set; }

    public int? TrainingFormId { get; set; }
    public TrainingForm? TrainingForm { get; set; }
}