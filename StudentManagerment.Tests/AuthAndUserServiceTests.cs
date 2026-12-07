using StudentManagement.Application.Models;
using StudentManagement.Domain.Constants;
using Xunit;

namespace StudentManagerment.Tests;

public sealed class AuthAndUserServiceTests
{
    [Fact]
    public async Task LoginAsync_ValidAdmin_ReturnsTokenWithPermissions()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var result = await ctx.AuthService.LoginAsync(new LoginRequest
        {
            Email = "admin@gmail.com",
            Password = "123456"
        });

        Assert.True(result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.Equal(SystemRoles.Admin, result.User?.Role);
    }

    [Fact]
    public async Task RegisterAsync_Student_CreatesLinkedStudentProfile()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var result = await ctx.AuthService.RegisterAsync(new RegisterRequest
        {
            FullName = "Nguyễn Văn Test",
            Email = "newstudent@school.edu.vn",
            Password = "password123",
            ConfirmPassword = "password123",
            AccountType = SystemRoles.Student
        });

        Assert.True(result.Success);
        var linkedStudent = await ctx.StudentService.GetByEmailAsync("newstudent@school.edu.vn");
        Assert.NotNull(linkedStudent);
        Assert.Equal("Nguyễn Văn Test", linkedStudent!.FullName);
    }

    [Fact]
    public async Task AdminCreateUser_StudentRole_AlsoCreatesLinkedStudentProfile()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var roles = await ctx.RoleService.GetAllAsync();
        var studentRole = roles.First(r => r.Name == SystemRoles.Student);

        var created = await ctx.UserService.CreateAsync(new AdminCreateUserRequest
        {
            FullName = "Trần Thị Admin Tạo",
            Email = "admincreated@school.edu.vn",
            Password = "password123",
            RoleId = studentRole.Id
        });

        Assert.True(created.Succeeded);
        var linkedStudent = await ctx.StudentService.GetByEmailAsync("admincreated@school.edu.vn");
        Assert.NotNull(linkedStudent);
        Assert.Equal("Trần Thị Admin Tạo", linkedStudent!.FullName);
    }

    [Fact]
    public async Task ChangePasswordAndResetPassword_WorkAsExpected()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var users = await ctx.UserService.GetAllAsync();
        var studentUser = users.First(u => u.Email == "student@gmail.com");

        var wrongCurrent = await ctx.UserService.ChangePasswordAsync(studentUser.Id, new ChangePasswordRequest
        {
            CurrentPassword = "wrong",
            NewPassword = "newpassword1",
            ConfirmPassword = "newpassword1"
        });
        Assert.False(wrongCurrent.Succeeded);

        var changed = await ctx.UserService.ChangePasswordAsync(studentUser.Id, new ChangePasswordRequest
        {
            CurrentPassword = "123456",
            NewPassword = "newpassword1",
            ConfirmPassword = "newpassword1"
        });
        Assert.True(changed.Succeeded);

        var loginWithNew = await ctx.AuthService.LoginAsync(new LoginRequest
        {
            Email = "student@gmail.com",
            Password = "newpassword1"
        });
        Assert.True(loginWithNew.Success);

        var reset = await ctx.UserService.ResetPasswordAsync(studentUser.Id, new ResetPasswordRequest
        {
            NewPassword = "resetpassword2"
        });
        Assert.True(reset.Succeeded);

        var loginAfterReset = await ctx.AuthService.LoginAsync(new LoginRequest
        {
            Email = "student@gmail.com",
            Password = "resetpassword2"
        });
        Assert.True(loginAfterReset.Success);
    }

    [Fact]
    public async Task DeleteUser_CannotDeleteLastActiveAdminOrSelf()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var users = await ctx.UserService.GetAllAsync();
        var admin = users.First(u => u.Email == "admin@gmail.com");

        var selfDelete = await ctx.UserService.DeleteAsync(admin.Id, admin.Id);
        Assert.False(selfDelete.Succeeded);

        var lastAdminDelete = await ctx.UserService.DeleteAsync(admin.Id, 9999);
        Assert.False(lastAdminDelete.Succeeded);
    }

    [Fact]
    public async Task ProvisionStudentAsync_OnlyGmailAndPhone_AutoGeneratesCodePasswordAndAllowsLogin()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var provisioned = await ctx.UserService.ProvisionStudentAsync(new ProvisionStudentAccountRequest
        {
            Email = "tran.minh.khoa@gmail.com",
            PhoneNumber = "0988777666"
        });

        Assert.True(provisioned.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(provisioned.StudentCode));
        Assert.False(string.IsNullOrWhiteSpace(provisioned.GeneratedPassword));
        Assert.Equal("Tran Minh Khoa", provisioned.FullName);
        Assert.Equal("0988777666", provisioned.PhoneNumber);

        // Student profile is automatically created with phone number
        var student = await ctx.StudentService.GetByEmailAsync("tran.minh.khoa@gmail.com");
        Assert.NotNull(student);
        Assert.Equal("0988777666", student!.PhoneNumber);
        Assert.Equal(provisioned.StudentCode, student.StudentCode);

        // Student can immediately log in with the auto-generated password
        var login = await ctx.AuthService.LoginAsync(new LoginRequest
        {
            Email = "tran.minh.khoa@gmail.com",
            Password = provisioned.GeneratedPassword!
        });
        Assert.True(login.Success);
        Assert.Equal(SystemRoles.Student, login.User?.Role);
    }

    [Fact]
    public async Task ProvisionTeacherAsync_OnlyGmailAndPhone_AutoGeneratesPasswordAndAllowsLogin()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var provisioned = await ctx.UserService.ProvisionStudentAsync(new ProvisionStudentAccountRequest
        {
            AccountType = SystemRoles.Teacher,
            Email = "le.hoang.nam@gmail.com",
            PhoneNumber = "0911222333",
            Department = "Kỹ thuật phần mềm"
        });

        Assert.True(provisioned.Succeeded);
        Assert.Equal(SystemRoles.Teacher, provisioned.AccountType);
        Assert.False(string.IsNullOrWhiteSpace(provisioned.GeneratedPassword));
        Assert.Equal("Le Hoang Nam", provisioned.FullName);

        var instructors = await ctx.InstructorService.GetAllAsync();
        var teacherProfile = instructors.FirstOrDefault(i => i.Email == "le.hoang.nam@gmail.com");
        Assert.NotNull(teacherProfile);
        Assert.Equal("0911222333", teacherProfile!.PhoneNumber);
        Assert.Equal("Kỹ thuật phần mềm", teacherProfile.Department);

        var login = await ctx.AuthService.LoginAsync(new LoginRequest
        {
            Email = "le.hoang.nam@gmail.com",
            Password = provisioned.GeneratedPassword!
        });
        Assert.True(login.Success);
        Assert.Equal(SystemRoles.Teacher, login.User?.Role);
    }
}
