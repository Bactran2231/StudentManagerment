using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Infrastructure.Persistence;
using StudentManagement.Infrastructure.Repositories;
using StudentManagement.Infrastructure.Security;

namespace StudentManagerment.Tests;

internal static class TestDbHelper
{
    public static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    public static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = CreateContext();
        var passwordService = new PasswordService();
        await DatabaseInitializer.InitializeAsync(context, passwordService);
        return context;
    }

    public static JwtTokenGenerator CreateJwtTokenGenerator() =>
        new(Options.Create(new JwtOptions
        {
            Key = "StudentManagement_Test_SecretKey_At_Least_32_Bytes_Long_2026",
            Issuer = "StudentManagement",
            Audience = "StudentManagementUsers",
            ExpirationMinutes = 60
        }));

    public static (
        AuthService AuthService,
        UserService UserService,
        RoleService RoleService,
        StudentService StudentService,
        CourseService CourseService,
        InstructorService InstructorService,
        EnrollmentService EnrollmentService) CreateServices(ApplicationDbContext context)
    {
        var studentRepo = new StudentRepository(context);
        var courseRepo = new CourseRepository(context);
        var instructorRepo = new InstructorRepository(context);
        var enrollmentRepo = new EnrollmentRepository(context);
        var userRepo = new UserRepository(context);
        var roleRepo = new RoleRepository(context);

        var passwordService = new PasswordService();
        var jwtGenerator = CreateJwtTokenGenerator();
        var linkedProfileService = new LinkedProfileService(studentRepo, instructorRepo);

        return (
            new AuthService(userRepo, roleRepo, linkedProfileService, passwordService, jwtGenerator),
            new UserService(userRepo, roleRepo, linkedProfileService, passwordService),
            new RoleService(roleRepo),
            new StudentService(studentRepo),
            new CourseService(courseRepo),
            new InstructorService(instructorRepo),
            new EnrollmentService(enrollmentRepo, studentRepo, courseRepo));
    }
}
