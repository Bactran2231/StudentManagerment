using StudentManagement.Application.Models;
using StudentManagement.Domain.Constants;
using Xunit;

namespace StudentManagerment.Tests;

public sealed class EnrollmentAndRoleServiceTests
{
    [Fact]
    public async Task EnrollmentService_PreventsDuplicatesAndEnforcesInstructorScopeOnGrading()
    {
        await using var db = await TestDbHelper.CreateSeededContextAsync();
        var services = TestDbHelper.CreateServices(db);

        var students = await services.StudentService.GetAllAsync();
        var courses = await services.CourseService.GetAllAsync();
        var sv001 = students.Single(s => s.StudentCode == "SV001");
        var cs101 = courses.Single(c => c.CourseCode == "CS101"); // assigned to instructor@gmail.com
        var ma201 = courses.Single(c => c.CourseCode == "MA201"); // assigned to quocbao@school.edu.vn

        var enroll1 = await services.EnrollmentService.EnrollAsync(new CreateEnrollmentRequest
        {
            StudentId = sv001.Id,
            CourseId = cs101.Id,
            Notes = "Kỳ Fall 2026"
        });
        Assert.True(enroll1.Succeeded);

        var duplicate = await services.EnrollmentService.EnrollAsync(new CreateEnrollmentRequest
        {
            StudentId = sv001.Id,
            CourseId = cs101.Id
        });
        Assert.False(duplicate.Succeeded);

        var enrollMa = await services.EnrollmentService.EnrollAsync(new CreateEnrollmentRequest
        {
            StudentId = sv001.Id,
            CourseId = ma201.Id
        });
        Assert.True(enrollMa.Succeeded);

        var allEnrollments = await services.EnrollmentService.GetByStudentIdAsync(sv001.Id);
        var csEnrollment = allEnrollments.Single(e => e.CourseId == cs101.Id);
        var maEnrollment = allEnrollments.Single(e => e.CourseId == ma201.Id);

        // Teacher of CS101 cannot grade MA201
        var forbiddenGrade = await services.EnrollmentService.UpdateAsync(
            maEnrollment.Id,
            new UpdateEnrollmentRequest { Score = 8.5m, Status = EnrollmentStatuses.Completed },
            instructorEmailScope: "teacher@gmail.com");
        Assert.False(forbiddenGrade.Succeeded);

        // Teacher of CS101 can grade CS101
        var allowedGrade = await services.EnrollmentService.UpdateAsync(
            csEnrollment.Id,
            new UpdateEnrollmentRequest { Score = 9.25m, Status = EnrollmentStatuses.Completed, Notes = "Xuất sắc" },
            instructorEmailScope: "teacher@gmail.com");
        Assert.True(allowedGrade.Succeeded);

        var updated = await services.EnrollmentService.GetByIdAsync(csEnrollment.Id);
        Assert.Equal(9.25m, updated?.Score);
        Assert.Equal(EnrollmentStatuses.Completed, updated?.Status);
    }

    [Fact]
    public async Task RoleService_SupportsCustomPermissionsAndProtectsSystemRoles()
    {
        await using var db = await TestDbHelper.CreateSeededContextAsync();
        var services = TestDbHelper.CreateServices(db);

        var create = await services.RoleService.CreateAsync(new CreateRoleRequest
        {
            Name = "TeachingAssistant",
            Description = "Trợ giảng hỗ trợ chấm điểm",
            Permissions = [Permissions.StudentsView, Permissions.EnrollmentsView, Permissions.EnrollmentsGrade, "invalid.perm"]
        });
        Assert.True(create.Succeeded);

        var roles = await services.RoleService.GetAllAsync();
        var taRole = roles.Single(r => r.Name == "TeachingAssistant");
        var parsed = Permissions.Parse(taRole.Permissions);
        Assert.Equal(3, parsed.Count);
        Assert.Contains(Permissions.EnrollmentsGrade, parsed);

        var adminRole = roles.Single(r => r.Name == SystemRoles.Admin);
        var deleteSystem = await services.RoleService.DeleteAsync(adminRole.Id);
        Assert.False(deleteSystem.Succeeded);

        var deleteCustom = await services.RoleService.DeleteAsync(taRole.Id);
        Assert.True(deleteCustom.Succeeded);
    }
}
