using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Security;

namespace StudentManagement.Controllers.Api;

[ApiController]
[Route("api")]
[ProtectedRoute]
public sealed class ManagementApiController(
    IRoleService roleService,
    IUserService userService,
    IEnrollmentService enrollmentService,
    IStudentService studentService,
    ICourseService courseService,
    IInstructorService instructorService) : ControllerBase
{
    // --- ROLES ---
    [HttpGet("roles")]
    [ProtectedRoute(Permission = Permissions.RolesManage)]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await roleService.GetAllAsync(cancellationToken);
        return Ok(roles.Select(r => new
        {
            r.Id,
            r.Name,
            r.Description,
            Permissions = Permissions.Parse(r.Permissions),
            UserCount = r.Users.Count,
            r.CreatedAt
        }));
    }

    [HttpPost("roles")]
    [ProtectedRoute(Permission = Permissions.RolesManage)]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var result = await roleService.CreateAsync(request, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã tạo vai trò." }) : BadRequest(new { message = result.ErrorMessage });
    }

    [HttpPut("roles/{id:int}")]
    [ProtectedRoute(Permission = Permissions.RolesManage)]
    public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var result = await roleService.UpdateAsync(id, request, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã cập nhật vai trò." }) : BadRequest(new { message = result.ErrorMessage });
    }

    [HttpDelete("roles/{id:int}")]
    [ProtectedRoute(Permission = Permissions.RolesManage)]
    public async Task<IActionResult> DeleteRole(int id, CancellationToken cancellationToken)
    {
        var result = await roleService.DeleteAsync(id, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã xóa vai trò." }) : BadRequest(new { message = result.ErrorMessage });
    }

    // --- USERS ---
    [HttpGet("users")]
    [ProtectedRoute(Permission = Permissions.UsersManage)]
    public async Task<IActionResult> GetUsers([FromQuery] string? search = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var users = await userService.GetAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users.Where(u =>
                u.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var paged = PagedResult<User>.Create(users, page, pageSize, search);
        return Ok(new
        {
            paged.Page,
            paged.PageSize,
            paged.TotalCount,
            paged.TotalPages,
            Items = paged.Items.Select(u => new { u.Id, u.FullName, u.Email, Role = u.Role?.Name, u.RoleId, u.IsActive, u.CreatedAt })
        });
    }

    [HttpPost("users")]
    [ProtectedRoute(Permission = Permissions.UsersManage)]
    public async Task<IActionResult> CreateUser([FromBody] AdminCreateUserRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var result = await userService.CreateAsync(request, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã tạo tài khoản." }) : BadRequest(new { message = result.ErrorMessage });
    }

    [HttpPost("users/provision-student")]
    [ProtectedRoute(Permission = Permissions.UsersManage)]
    public async Task<IActionResult> ProvisionStudent([FromBody] ProvisionStudentAccountRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var result = await userService.ProvisionStudentAsync(request, cancellationToken);
        if (!result.Succeeded) return BadRequest(new { message = result.ErrorMessage });
        return Ok(new
        {
            message = "Đã cấp tài khoản sinh viên tự động.",
            result.StudentCode,
            result.FullName,
            result.Email,
            result.PhoneNumber,
            result.GeneratedPassword
        });
    }

    [HttpPut("users/{id:int}")]
    [ProtectedRoute(Permission = Permissions.UsersManage)]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var result = await userService.UpdateDetailsAsync(id, User.GetUserId(), request, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã cập nhật tài khoản." }) : BadRequest(new { message = result.ErrorMessage });
    }

    [HttpPut("users/{id:int}/role")]
    [ProtectedRoute(Permission = Permissions.UsersManage)]
    public async Task<IActionResult> UpdateUserRole(int id, [FromBody] UpdateUserRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await userService.UpdateRoleAndStatusAsync(id, User.GetUserId(), request, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã cập nhật phân quyền." }) : BadRequest(new { message = result.ErrorMessage });
    }

    [HttpPost("users/{id:int}/reset-password")]
    [ProtectedRoute(Permission = Permissions.UsersManage)]
    public async Task<IActionResult> ResetUserPassword(int id, [FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var result = await userService.ResetPasswordAsync(id, request, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã đặt lại mật khẩu." }) : BadRequest(new { message = result.ErrorMessage });
    }

    [HttpDelete("users/{id:int}")]
    [ProtectedRoute(Permission = Permissions.UsersManage)]
    public async Task<IActionResult> DeleteUser(int id, CancellationToken cancellationToken)
    {
        var result = await userService.DeleteAsync(id, User.GetUserId(), cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã xóa tài khoản." }) : BadRequest(new { message = result.ErrorMessage });
    }

    // --- STUDENTS ---
    [HttpGet("students")]
    [ProtectedRoute(Permission = Permissions.StudentsView)]
    public async Task<IActionResult> GetStudents([FromQuery] string? search = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var students = await studentService.GetAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            students = students.Where(s =>
                s.StudentCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.Email.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var paged = PagedResult<Student>.Create(students, page, pageSize, search);
        return Ok(new
        {
            paged.Page,
            paged.PageSize,
            paged.TotalCount,
            paged.TotalPages,
            Items = paged.Items.Select(s => new { s.Id, s.StudentCode, s.FullName, s.Email, s.PhoneNumber, s.EnrolledOn })
        });
    }

    [HttpGet("students/{id:int}")]
    [ProtectedRoute(Permission = Permissions.StudentsView)]
    public async Task<IActionResult> GetStudentById(int id, CancellationToken cancellationToken)
    {
        var student = await studentService.GetByIdAsync(id, cancellationToken);
        if (student is null) return NotFound(new { message = "Không tìm thấy sinh viên." });
        var enrollments = await enrollmentService.GetByStudentIdAsync(id, cancellationToken);
        return Ok(new
        {
            student.Id,
            student.StudentCode,
            student.FullName,
            student.Email,
            student.PhoneNumber,
            student.EnrolledOn,
            Enrollments = enrollments.Select(e => new { e.Id, e.CourseId, CourseCode = e.Course?.CourseCode, CourseName = e.Course?.Name, e.Score, e.Status, e.Notes })
        });
    }

    [HttpPost("students")]
    [ProtectedRoute(Permission = Permissions.StudentsManage)]
    public async Task<IActionResult> CreateStudent([FromBody] UpsertStudentRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (!await studentService.IsStudentCodeAvailableAsync(request.StudentCode, cancellationToken: cancellationToken))
            return Conflict(new { message = "Mã sinh viên đã tồn tại." });
        if (!await studentService.IsEmailAvailableAsync(request.Email, cancellationToken: cancellationToken))
            return Conflict(new { message = "Email sinh viên đã tồn tại." });

        var student = new Student
        {
            StudentCode = request.StudentCode,
            FullName = request.FullName,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            EnrolledOn = request.EnrolledOn ?? DateTime.Today
        };
        await studentService.CreateAsync(student, cancellationToken);
        return CreatedAtAction(nameof(GetStudentById), new { id = student.Id }, new { student.Id, student.StudentCode, student.FullName, student.Email, student.PhoneNumber, student.EnrolledOn });
    }

    [HttpPut("students/{id:int}")]
    [ProtectedRoute(Permission = Permissions.StudentsManage)]
    public async Task<IActionResult> UpdateStudent(int id, [FromBody] UpsertStudentRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (!await studentService.IsStudentCodeAvailableAsync(request.StudentCode, id, cancellationToken))
            return Conflict(new { message = "Mã sinh viên đã tồn tại." });
        if (!await studentService.IsEmailAvailableAsync(request.Email, id, cancellationToken))
            return Conflict(new { message = "Email sinh viên đã tồn tại." });

        var updated = await studentService.UpdateAsync(id, new Student
        {
            StudentCode = request.StudentCode,
            FullName = request.FullName,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            EnrolledOn = request.EnrolledOn ?? DateTime.Today
        }, cancellationToken);

        return updated ? Ok(new { message = "Đã cập nhật sinh viên." }) : NotFound(new { message = "Không tìm thấy sinh viên." });
    }

    [HttpDelete("students/{id:int}")]
    [ProtectedRoute(Permission = Permissions.StudentsManage)]
    public async Task<IActionResult> DeleteStudent(int id, CancellationToken cancellationToken)
    {
        var deleted = await studentService.DeleteAsync(id, cancellationToken);
        return deleted ? Ok(new { message = "Đã xóa sinh viên." }) : NotFound(new { message = "Không tìm thấy sinh viên." });
    }

    // --- COURSES ---
    [HttpGet("courses")]
    [ProtectedRoute(Permission = Permissions.CoursesView)]
    public async Task<IActionResult> GetCourses([FromQuery] string? search = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var courses = await courseService.GetAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            courses = courses.Where(c =>
                c.CourseCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var paged = PagedResult<Course>.Create(courses, page, pageSize, search);
        return Ok(new
        {
            paged.Page,
            paged.PageSize,
            paged.TotalCount,
            paged.TotalPages,
            Items = paged.Items.Select(c => new { c.Id, c.CourseCode, c.Name, c.Credits, c.InstructorId, InstructorName = c.Instructor?.FullName })
        });
    }

    [HttpGet("courses/{id:int}")]
    [ProtectedRoute(Permission = Permissions.CoursesView)]
    public async Task<IActionResult> GetCourseById(int id, CancellationToken cancellationToken)
    {
        var course = await courseService.GetByIdAsync(id, cancellationToken);
        if (course is null) return NotFound(new { message = "Không tìm thấy học phần." });
        var enrollments = await enrollmentService.GetByCourseIdAsync(id, cancellationToken);
        return Ok(new
        {
            course.Id,
            course.CourseCode,
            course.Name,
            course.Credits,
            course.InstructorId,
            InstructorName = course.Instructor?.FullName,
            Enrollments = enrollments.Select(e => new { e.Id, e.StudentId, StudentCode = e.Student?.StudentCode, StudentName = e.Student?.FullName, e.Score, e.Status, e.Notes })
        });
    }

    [HttpPost("courses")]
    [ProtectedRoute(Permission = Permissions.CoursesManage)]
    public async Task<IActionResult> CreateCourse([FromBody] UpsertCourseRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (!await courseService.IsCourseCodeAvailableAsync(request.CourseCode, cancellationToken: cancellationToken))
            return Conflict(new { message = "Mã học phần đã tồn tại." });

        var course = new Course
        {
            CourseCode = request.CourseCode,
            Name = request.Name,
            Credits = request.Credits,
            InstructorId = request.InstructorId
        };
        await courseService.CreateAsync(course, cancellationToken);
        return CreatedAtAction(nameof(GetCourseById), new { id = course.Id }, new { course.Id, course.CourseCode, course.Name, course.Credits, course.InstructorId });
    }

    [HttpPut("courses/{id:int}")]
    [ProtectedRoute(Permission = Permissions.CoursesManage)]
    public async Task<IActionResult> UpdateCourse(int id, [FromBody] UpsertCourseRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (!await courseService.IsCourseCodeAvailableAsync(request.CourseCode, id, cancellationToken))
            return Conflict(new { message = "Mã học phần đã tồn tại." });

        var updated = await courseService.UpdateAsync(id, new Course
        {
            CourseCode = request.CourseCode,
            Name = request.Name,
            Credits = request.Credits,
            InstructorId = request.InstructorId
        }, cancellationToken);

        return updated ? Ok(new { message = "Đã cập nhật học phần." }) : NotFound(new { message = "Không tìm thấy học phần." });
    }

    [HttpDelete("courses/{id:int}")]
    [ProtectedRoute(Permission = Permissions.CoursesManage)]
    public async Task<IActionResult> DeleteCourse(int id, CancellationToken cancellationToken)
    {
        var deleted = await courseService.DeleteAsync(id, cancellationToken);
        return deleted ? Ok(new { message = "Đã xóa học phần." }) : NotFound(new { message = "Không tìm thấy học phần." });
    }

    // --- INSTRUCTORS ---
    [HttpGet("instructors")]
    [ProtectedRoute(Permission = Permissions.InstructorsView)]
    public async Task<IActionResult> GetInstructors([FromQuery] string? search = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var instructors = await instructorService.GetAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            instructors = instructors.Where(i =>
                i.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.Department.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var paged = PagedResult<Instructor>.Create(instructors, page, pageSize, search);
        return Ok(new
        {
            paged.Page,
            paged.PageSize,
            paged.TotalCount,
            paged.TotalPages,
            Items = paged.Items.Select(i => new { i.Id, i.FullName, i.Email, i.Department })
        });
    }

    [HttpPost("instructors")]
    [ProtectedRoute(Permission = Permissions.InstructorsManage)]
    public async Task<IActionResult> CreateInstructor([FromBody] UpsertInstructorRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (!await instructorService.IsEmailAvailableAsync(request.Email, cancellationToken: cancellationToken))
            return Conflict(new { message = "Email giảng viên đã tồn tại." });

        var instructor = new Instructor
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Department = request.Department.Trim()
        };
        await instructorService.CreateAsync(instructor, cancellationToken);
        return Ok(new { instructor.Id, instructor.FullName, instructor.Email, instructor.Department });
    }

    [HttpPut("instructors/{id:int}")]
    [ProtectedRoute(Permission = Permissions.InstructorsManage)]
    public async Task<IActionResult> UpdateInstructor(int id, [FromBody] UpsertInstructorRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (!await instructorService.IsEmailAvailableAsync(request.Email, id, cancellationToken))
            return Conflict(new { message = "Email giảng viên đã tồn tại." });

        var updated = await instructorService.UpdateAsync(id, new Instructor
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Department = request.Department.Trim()
        }, cancellationToken);

        return updated ? Ok(new { message = "Đã cập nhật giảng viên." }) : NotFound(new { message = "Không tìm thấy giảng viên." });
    }

    [HttpDelete("instructors/{id:int}")]
    [ProtectedRoute(Permission = Permissions.InstructorsManage)]
    public async Task<IActionResult> DeleteInstructor(int id, CancellationToken cancellationToken)
    {
        var deleted = await instructorService.DeleteAsync(id, cancellationToken);
        return deleted ? Ok(new { message = "Đã xóa giảng viên." }) : NotFound(new { message = "Không tìm thấy giảng viên." });
    }

    // --- ENROLLMENTS ---
    [HttpGet("enrollments")]
    public async Task<IActionResult> GetEnrollments(CancellationToken cancellationToken)
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var enrollments = !User.HasPermission(Permissions.EnrollmentsView)
            ? await enrollmentService.GetForStudentEmailAsync(email, cancellationToken)
            : await enrollmentService.GetAllAsync(cancellationToken);

        return Ok(enrollments.Select(e => new
        {
            e.Id,
            e.StudentId,
            StudentCode = e.Student?.StudentCode,
            StudentName = e.Student?.FullName,
            e.CourseId,
            CourseCode = e.Course?.CourseCode,
            CourseName = e.Course?.Name,
            InstructorName = e.Course?.Instructor?.FullName,
            e.Score,
            e.Status,
            e.EnrolledAt,
            e.UpdatedAt,
            e.Notes
        }));
    }

    [HttpPost("enrollments")]
    [ProtectedRoute(Permission = Permissions.EnrollmentsManage)]
    public async Task<IActionResult> CreateEnrollment([FromBody] CreateEnrollmentRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var result = await enrollmentService.EnrollAsync(request, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã ghi danh sinh viên vào học phần." }) : BadRequest(new { message = result.ErrorMessage });
    }

    [HttpPut("enrollments/{id:int}")]
    [ProtectedRoute(Permission = Permissions.EnrollmentsGrade)]
    public async Task<IActionResult> UpdateEnrollment(int id, [FromBody] UpdateEnrollmentRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var instructorScope = User.HasPermission(Permissions.EnrollmentsManage)
            ? null
            : User.FindFirstValue(ClaimTypes.Email);

        var result = await enrollmentService.UpdateAsync(id, request, instructorScope, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã cập nhật điểm và trạng thái ghi danh." }) : BadRequest(new { message = result.ErrorMessage });
    }

    [HttpDelete("enrollments/{id:int}")]
    [ProtectedRoute(Permission = Permissions.EnrollmentsManage)]
    public async Task<IActionResult> DeleteEnrollment(int id, CancellationToken cancellationToken)
    {
        var result = await enrollmentService.UnenrollAsync(id, cancellationToken);
        return result.Succeeded ? Ok(new { message = "Đã hủy ghi danh." }) : BadRequest(new { message = result.ErrorMessage });
    }
}
