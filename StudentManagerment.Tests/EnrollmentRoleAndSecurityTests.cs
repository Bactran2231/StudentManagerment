using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using StudentManagement.Application.Models;
using StudentManagement.Domain.Constants;
using StudentManagement.Security;
using Xunit;

namespace StudentManagerment.Tests;

public sealed class EnrollmentRoleAndSecurityTests
{
    [Fact]
    public async Task EnrollmentService_GradingRespectsInstructorOwnership()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var enrollments = await ctx.EnrollmentService.GetAllAsync();
        var enrollment = enrollments.First();

        // Wrong instructor cannot grade
        var denied = await ctx.EnrollmentService.UpdateAsync(
            enrollment.Id,
            new UpdateEnrollmentRequest { Score = 9.0m, Status = EnrollmentStatuses.Completed, Notes = "Tốt" },
            instructorEmailScope: "other-instructor@school.edu.vn");
        Assert.False(denied.Succeeded);

        // Assigned teacher can grade
        var allowed = await ctx.EnrollmentService.UpdateAsync(
            enrollment.Id,
            new UpdateEnrollmentRequest { Score = 8.75m, Status = EnrollmentStatuses.Completed, Notes = "Hoàn thành tốt" },
            instructorEmailScope: "teacher@gmail.com");
        Assert.True(allowed.Succeeded);

        var updated = await ctx.EnrollmentService.GetByIdAsync(enrollment.Id);
        Assert.Equal(8.75m, updated?.Score);
        Assert.Equal(EnrollmentStatuses.Completed, updated?.Status);
    }

    [Fact]
    public async Task RoleService_CustomRolePermissionsCanBeCreatedUpdatedAndDeleted()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var created = await ctx.RoleService.CreateAsync(new CreateRoleRequest
        {
            Name = "TeachingAssistant",
            Description = "Trợ giảng",
            Permissions = [Permissions.StudentsView, Permissions.EnrollmentsView, "invalid.perm"]
        });
        Assert.True(created.Succeeded);

        var roles = await ctx.RoleService.GetAllAsync();
        var taRole = roles.First(r => r.Name == "TeachingAssistant");
        var parsed = Permissions.Parse(taRole.Permissions);
        Assert.Contains(Permissions.StudentsView, parsed);
        Assert.Contains(Permissions.EnrollmentsView, parsed);
        Assert.DoesNotContain("invalid.perm", parsed);

        var updated = await ctx.RoleService.UpdateAsync(taRole.Id, new UpdateRoleRequest
        {
            Description = "Trợ giảng cấp cao",
            Permissions = [Permissions.StudentsView, Permissions.EnrollmentsGrade]
        });
        Assert.True(updated.Succeeded);

        var deleted = await ctx.RoleService.DeleteAsync(taRole.Id);
        Assert.True(deleted.Succeeded);

        // Protected Admin role cannot be deleted
        var adminRole = roles.First(r => r.Name == SystemRoles.Admin);
        var deleteAdmin = await ctx.RoleService.DeleteAsync(adminRole.Id);
        Assert.False(deleteAdmin.Succeeded);
    }

    [Fact]
    public async Task StudentService_ChecksDuplicateEmailAndCode()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        Assert.False(await ctx.StudentService.IsStudentCodeAvailableAsync("SV001"));
        Assert.False(await ctx.StudentService.IsEmailAvailableAsync("student@gmail.com"));
        Assert.True(await ctx.StudentService.IsEmailAvailableAsync("unique-student@school.edu.vn"));
    }

    [Fact]
    public void ProtectedRouteAttribute_EnforcesPermissionsAndAdminBypass()
    {
        var attr = new ProtectedRouteAttribute { Permission = Permissions.StudentsManage };

        // Unauthenticated -> ChallengeResult
        var anonCtx = CreateAuthContext(new ClaimsPrincipal(new ClaimsIdentity()));
        attr.OnAuthorization(anonCtx);
        Assert.IsType<ChallengeResult>(anonCtx.Result);

        // Custom role WITHOUT permission -> ForbidResult
        var taIdentity = new ClaimsIdentity([
            new Claim(ClaimTypes.Name, "TA"),
            new Claim(ClaimTypes.Role, "TA"),
            new Claim("permission", Permissions.StudentsView)
        ], "Bearer");
        var forbidCtx = CreateAuthContext(new ClaimsPrincipal(taIdentity));
        attr.OnAuthorization(forbidCtx);
        Assert.IsType<ForbidResult>(forbidCtx.Result);

        // Custom role WITH permission -> Allowed (Result is null)
        var allowedIdentity = new ClaimsIdentity([
            new Claim(ClaimTypes.Name, "AcademicStaff"),
            new Claim(ClaimTypes.Role, "AcademicStaff"),
            new Claim("permission", Permissions.StudentsManage)
        ], "Bearer");
        var allowedCtx = CreateAuthContext(new ClaimsPrincipal(allowedIdentity));
        attr.OnAuthorization(allowedCtx);
        Assert.Null(allowedCtx.Result);

        // Admin always allowed
        var adminIdentity = new ClaimsIdentity([
            new Claim(ClaimTypes.Name, "Admin"),
            new Claim(ClaimTypes.Role, SystemRoles.Admin)
        ], "Bearer");
        var adminCtx = CreateAuthContext(new ClaimsPrincipal(adminIdentity));
        attr.OnAuthorization(adminCtx);
        Assert.Null(adminCtx.Result);
    }

    private static AuthorizationFilterContext CreateAuthContext(ClaimsPrincipal user)
    {
        var httpContext = new DefaultHttpContext { User = user };
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        return new AuthorizationFilterContext(actionContext, []);
    }
}
