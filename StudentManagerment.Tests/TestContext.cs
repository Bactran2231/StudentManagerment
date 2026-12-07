using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Infrastructure.Persistence;
using StudentManagement.Infrastructure.Repositories;
using StudentManagement.Infrastructure.Security;

namespace StudentManagerment.Tests;

internal sealed class TestContext : IDisposable
{
    public ApplicationDbContext Db { get; }
    public PasswordService PasswordService { get; }
    public JwtTokenGenerator JwtTokenGenerator { get; }
    public LinkedProfileService LinkedProfileService { get; }
    public AuthService AuthService { get; }
    public UserService UserService { get; }
    public RoleService RoleService { get; }
    public StudentService StudentService { get; }
    public CourseService CourseService { get; }
    public InstructorService InstructorService { get; }
    public EnrollmentService EnrollmentService { get; }

    public TestContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"StudentManagementTest_{Guid.NewGuid():N}")
            .Options;

        Db = new ApplicationDbContext(options);
        PasswordService = new PasswordService();
        JwtTokenGenerator = new JwtTokenGenerator(Options.Create(new JwtOptions
        {
            Key = "Test_JWT_Secret_Key_For_Unit_Tests_At_Least_32_Bytes_Long_1234",
            Issuer = "StudentManagement",
            Audience = "StudentManagementUsers",
            ExpirationMinutes = 60
        }));

        var userRepo = new UserRepository(Db);
        var roleRepo = new RoleRepository(Db);
        var studentRepo = new StudentRepository(Db);
        var instructorRepo = new InstructorRepository(Db);
        var courseRepo = new CourseRepository(Db);
        var enrollmentRepo = new EnrollmentRepository(Db);

        LinkedProfileService = new LinkedProfileService(studentRepo, instructorRepo);
        AuthService = new AuthService(userRepo, roleRepo, LinkedProfileService, PasswordService, JwtTokenGenerator);
        UserService = new UserService(userRepo, roleRepo, LinkedProfileService, PasswordService);
        RoleService = new RoleService(roleRepo);
        StudentService = new StudentService(studentRepo);
        CourseService = new CourseService(courseRepo);
        InstructorService = new InstructorService(instructorRepo);
        EnrollmentService = new EnrollmentService(enrollmentRepo, studentRepo, courseRepo);
    }

    public async Task SeedDefaultsAsync() =>
        await DatabaseInitializer.InitializeAsync(Db, PasswordService);

    public void Dispose() => Db.Dispose();
}
