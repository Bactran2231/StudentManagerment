using System.ComponentModel.DataAnnotations;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Models;

public sealed record OperationResult(bool Succeeded, string? ErrorMessage = null)
{
    public static OperationResult Ok() => new(true);
    public static OperationResult Fail(string message) => new(false, message);
}

public sealed class CreateRoleRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên vai trò."), StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    public List<string>? Permissions { get; set; }
}

public sealed class UpdateRoleRequest
{
    [StringLength(200)]
    public string? Description { get; set; }

    public List<string>? Permissions { get; set; }
}

public sealed class AdminCreateUserRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn vai trò.")]
    public int RoleId { get; set; }
}

public sealed class ProvisionStudentAccountRequest
{
    [Required(ErrorMessage = "Vui lòng nhập Gmail."), EmailAddress(ErrorMessage = "Gmail không hợp lệ."), StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."), StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [StringLength(120)]
    public string? FullName { get; set; }

    // "Student" hoặc "Teacher"
    [StringLength(20)]
    public string AccountType { get; set; } = "Student";

    [StringLength(100)]
    public string? Department { get; set; }
}

public sealed record ProvisionStudentAccountResult(
    bool Succeeded,
    string? ErrorMessage = null,
    string? StudentCode = null,
    string? FullName = null,
    string? Email = null,
    string? PhoneNumber = null,
    string? GeneratedPassword = null,
    string? AccountType = null)
{
    public static ProvisionStudentAccountResult Fail(string message) => new(false, message);

    public static ProvisionStudentAccountResult Ok(string? studentCode, string fullName, string email, string phoneNumber, string generatedPassword, string accountType = "Student") =>
        new(true, null, studentCode, fullName, email, phoneNumber, generatedPassword, accountType);
}

public sealed class UpdateUserRoleRequest
{
    [Range(1, int.MaxValue)]
    public int RoleId { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class UpdateUserRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn vai trò.")]
    public int RoleId { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class ResetPasswordRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới."), MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class UpdateProfileRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(120)]
    public string FullName { get; set; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới."), MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới."), Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class CreateEnrollmentRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn sinh viên.")]
    public int StudentId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn học phần.")]
    public int CourseId { get; set; }

    [StringLength(200)]
    public string? Notes { get; set; }
}

public sealed class UpdateEnrollmentRequest
{
    [Range(0, 10, ErrorMessage = "Điểm phải nằm trong khoảng từ 0 đến 10.")]
    public decimal? Score { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn trạng thái."), StringLength(30)]
    public string Status { get; set; } = "Active";

    [StringLength(200)]
    public string? Notes { get; set; }
}

public sealed class UpsertStudentRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mã sinh viên."), StringLength(20)]
    public string StudentCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    public string? PhoneNumber { get; set; }

    public DateTime? EnrolledOn { get; set; }
}

public sealed class UpsertCourseRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mã học phần."), StringLength(20)]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên học phần."), StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 12, ErrorMessage = "Số tín chỉ phải từ 1 đến 12.")]
    public int Credits { get; set; } = 3;

    public int? InstructorId { get; set; }
}

public sealed class UpsertInstructorRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập khoa / bộ môn."), StringLength(100)]
    public string Department { get; set; } = string.Empty;
}

public sealed class StudentDetailsViewModel
{
    public required Student Student { get; init; }
    public IReadOnlyList<Enrollment> Enrollments { get; init; } = [];
    public decimal? AverageScore => Enrollments.Where(e => e.Score.HasValue).Select(e => e.Score!.Value).DefaultIfEmpty().Average() is var avg
        && Enrollments.Any(e => e.Score.HasValue) ? Math.Round(avg, 2) : null;
    public int TotalCredits => Enrollments.Sum(e => e.Course?.Credits ?? 0);
}

public sealed class CourseDetailsViewModel
{
    public required Course Course { get; init; }
    public IReadOnlyList<Enrollment> Enrollments { get; init; } = [];
    public decimal? AverageScore => Enrollments.Any(e => e.Score.HasValue)
        ? Math.Round(Enrollments.Where(e => e.Score.HasValue).Average(e => e.Score!.Value), 2)
        : null;
}

public sealed class ProfileViewModel
{
    public int Id { get; init; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public IReadOnlyList<string> Permissions { get; init; } = [];
    public DateTime CreatedAt { get; init; }
}
