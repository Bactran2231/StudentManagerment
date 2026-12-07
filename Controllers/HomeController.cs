using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute]
public sealed class HomeController(
    IStudentService studentService,
    ICourseService courseService,
    IInstructorService instructorService,
    IEnrollmentService enrollmentService,
    IUserService userService,
    IRoleService roleService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var canManageUsers = User.HasPermission(Permissions.UsersManage);
        var canViewStudents = User.HasPermission(Permissions.StudentsView);
        var canViewAllEnrollments = User.HasPermission(Permissions.EnrollmentsView);
        var isInstructor = User.IsInRole(SystemRoles.Teacher) && !User.IsInRole(SystemRoles.Admin);
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        var students = canViewStudents ? await studentService.GetAllAsync(cancellationToken) : [];
        var courses = isInstructor
            ? await courseService.GetByInstructorEmailAsync(email, cancellationToken)
            : await courseService.GetAllAsync(cancellationToken);
        var instructors = await instructorService.GetAllAsync(cancellationToken);
        var enrollments = !canViewAllEnrollments
            ? await enrollmentService.GetForStudentEmailAsync(email, cancellationToken)
            : isInstructor
                ? await enrollmentService.GetForInstructorEmailAsync(email, cancellationToken)
                : await enrollmentService.GetAllAsync(cancellationToken);

        var userCount = canManageUsers ? (await userService.GetAllAsync(cancellationToken)).Count : 0;
        var roleCount = User.HasPermission(Permissions.RolesManage) ? (await roleService.GetAllAsync(cancellationToken)).Count : 0;

        var model = new DashboardViewModel
        {
            StudentCount = students.Count,
            CourseCount = courses.Count,
            InstructorCount = instructors.Count,
            EnrollmentCount = enrollments.Count,
            UserCount = userCount,
            RoleCount = roleCount,
            CurrentUserName = User.FindFirstValue(ClaimTypes.Name) ?? "Người dùng",
            CurrentUserRole = User.FindFirstValue(ClaimTypes.Role) ?? SystemRoles.Student,
            RecentStudents = students.Take(5).ToList(),
            Courses = courses.Take(5).ToList(),
            RecentEnrollments = enrollments.Take(5).ToList()
        };

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
