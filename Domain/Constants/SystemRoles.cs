namespace StudentManagement.Domain.Constants;

public static class SystemRoles
{
    public const string Admin = "Admin";
    public const string Teacher = "Teacher";
    public const string Student = "Student";

    public static readonly IReadOnlySet<string> ProtectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Admin,
        Teacher,
        Student
    };
}
