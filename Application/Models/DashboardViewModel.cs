using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Models;

public sealed class DashboardViewModel
{
    public int StudentCount { get; init; }
    public int CourseCount { get; init; }
    public int InstructorCount { get; init; }
    public int EnrollmentCount { get; init; }
    public int UserCount { get; init; }
    public int RoleCount { get; init; }
    public string CurrentUserName { get; init; } = string.Empty;
    public string CurrentUserRole { get; init; } = string.Empty;
    public IReadOnlyList<Student> RecentStudents { get; init; } = [];
    public IReadOnlyList<Course> Courses { get; init; } = [];
    public IReadOnlyList<Enrollment> RecentEnrollments { get; init; } = [];
}
