namespace StudentManagement.Domain.Constants;

public static class Permissions
{
    public const string StudentsView = "students.view";
    public const string StudentsManage = "students.manage";
    public const string CoursesView = "courses.view";
    public const string CoursesManage = "courses.manage";
    public const string InstructorsView = "instructors.view";
    public const string InstructorsManage = "instructors.manage";
    public const string EnrollmentsView = "enrollments.view";
    public const string EnrollmentsManage = "enrollments.manage";
    public const string EnrollmentsGrade = "enrollments.grade";
    public const string AttendanceManage = "attendance.manage";
    public const string FacultiesManage = "faculties.manage";
    public const string SemestersManage = "semesters.manage";
    public const string ClassesManage = "classes.manage";
    public const string NotificationsManage = "notifications.manage";
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";

    public static readonly IReadOnlyList<(string Key, string Label)> All =
    [
        (StudentsView, "Xem danh sách sinh viên"),
        (StudentsManage, "Thêm/sửa/xóa sinh viên"),
        (CoursesView, "Xem danh sách học phần"),
        (CoursesManage, "Thêm/sửa/xóa học phần"),
        (InstructorsView, "Xem danh sách giảng viên"),
        (InstructorsManage, "Thêm/sửa/xóa giảng viên"),
        (EnrollmentsView, "Xem toàn bộ danh sách ghi danh"),
        (EnrollmentsManage, "Thêm/xóa ghi danh sinh viên"),
        (EnrollmentsGrade, "Chấm điểm & cập nhật trạng thái ghi danh"),
        (AttendanceManage, "Điểm danh sinh viên theo từng tiết"),
        (FacultiesManage, "Quản lý Khoa & Hệ đào tạo"),
        (SemestersManage, "Quản lý Học kỳ & Đợt ĐKHP"),
        (ClassesManage, "Quản lý Lớp học phần & Thời khóa biểu"),
        (NotificationsManage, "Quản lý & gửi Thông báo toàn trường"),
        (UsersManage, "Quản lý tài khoản người dùng"),
        (RolesManage, "Quản lý vai trò & phân quyền")
    ];

    public static readonly IReadOnlySet<string> ValidKeys = new HashSet<string>(
        All.Select(x => x.Key),
        StringComparer.OrdinalIgnoreCase);

    public static string AdminDefaults => string.Join(",", All.Select(x => x.Key));

    public static string TeacherDefaults => string.Join(",",
    [
        StudentsView,
        CoursesView,
        InstructorsView,
        EnrollmentsView,
        EnrollmentsGrade,
        AttendanceManage
    ]);

    public static string StudentDefaults => string.Join(",",
    [
        CoursesView,
        InstructorsView
    ]);

    public static IReadOnlyList<string> Parse(string? permissions)
    {
        if (string.IsNullOrWhiteSpace(permissions))
        {
            return [];
        }

        return permissions
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(ValidKeys.Contains)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
