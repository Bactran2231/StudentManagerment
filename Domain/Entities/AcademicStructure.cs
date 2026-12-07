using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Domain.Entities;

public sealed class Faculty
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    public DateTime FoundedDate { get; set; } = DateTime.Today;

    [StringLength(300)]
    public string? Description { get; set; }

    public ICollection<FacultyTrainingForm> FacultyTrainingForms { get; set; } = new List<FacultyTrainingForm>();
    public ICollection<Student> Students { get; set; } = new List<Student>();
}

public sealed class TrainingForm
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public ICollection<FacultyTrainingForm> FacultyTrainingForms { get; set; } = new List<FacultyTrainingForm>();
    public ICollection<Student> Students { get; set; } = new List<Student>();
}

public sealed class FacultyTrainingForm
{
    public int FacultyId { get; set; }
    public Faculty? Faculty { get; set; }

    public int TrainingFormId { get; set; }
    public TrainingForm? TrainingForm { get; set; }
}
