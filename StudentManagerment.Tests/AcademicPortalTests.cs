using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using Xunit;

namespace StudentManagerment.Tests;

public sealed class AcademicPortalTests
{
    [Fact]
    public async Task CourseRegistry_DetectsScheduleConflictAndCapacity()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var registry = new CourseRegistryService(ctx.Db);
        var semester = await ctx.Db.Semesters.FirstAsync(s => s.RegistrationStatus == SemesterRegistrationStatuses.Open);
        var course2 = await ctx.Db.Courses.FirstAsync(c => c.CourseCode == "MA201");
        var course3 = await ctx.Db.Courses.FirstAsync(c => c.CourseCode == "SE301");

        // Student already enrolled in CS101.01 (Day 2, Period 1-3). Create conflicting class for MA201 on Day 2, Period 2-4
        var conflictingClass = new SubjectClass
        {
            ClassCode = "MA201.CONF",
            CourseId = course2.Id,
            SemesterId = semester.Id,
            MaxCapacity = 40,
            DayOfWeek = 2,
            StartPeriod = 2,
            PeriodCount = 3,
            Room = "C101"
        };
        // Non-conflicting class for SE301 on Day 5, Period 7-9
        var validClass = new SubjectClass
        {
            ClassCode = "SE301.OK",
            CourseId = course3.Id,
            SemesterId = semester.Id,
            MaxCapacity = 40,
            DayOfWeek = 5,
            StartPeriod = 7,
            PeriodCount = 3,
            Room = "C102"
        };
        ctx.Db.SubjectClasses.AddRange(conflictingClass, validClass);
        await ctx.Db.SaveChangesAsync();

        var conflictResult = await registry.RegisterStudentAsync("student@gmail.com", conflictingClass.Id);
        Assert.False(conflictResult.Succeeded);
        Assert.Contains("Trùng lịch", conflictResult.ErrorMessage);

        var okResult = await registry.RegisterStudentAsync("student@gmail.com", validClass.Id);
        Assert.True(okResult.Succeeded);

        var unregResult = await registry.UnregisterStudentAsync("student@gmail.com", validClass.Id);
        Assert.True(unregResult.Succeeded);
    }

    [Fact]
    public async Task Classroom_WeightedGradesAutoCalculateFinalScoreAndGpa()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var notifService = new NotificationService(ctx.Db);
        var classroom = new ClassroomService(ctx.Db, notifService);
        var scoreBoard = new ScoreBoardService(ctx.Db);

        var enrollment = await ctx.Db.Enrollments.Include(e => e.SubjectClass).FirstAsync();
        var components = await ctx.Db.ScoreComponents.Where(c => c.SubjectClassId == enrollment.SubjectClassId).ToListAsync();

        // Weight sum already 100% -> adding more must fail
        var overWeight = await classroom.AddScoreComponentAsync(enrollment.SubjectClassId!.Value, "Extra", 10);
        Assert.False(overWeight.Succeeded);

        // Save component scores: 10% * 9 + 20% * 8 + 20% * 8.5 + 50% * 9 = 0.9 + 1.6 + 1.7 + 4.5 = 8.70
        var scoreMap = new Dictionary<int, decimal?>
        {
            [components.First(c => c.Name == "Chuyên cần").Id] = 9m,
            [components.First(c => c.Name == "Quá trình").Id] = 8m,
            [components.First(c => c.Name == "Giữa kỳ").Id] = 8.5m,
            [components.First(c => c.Name == "Cuối kỳ").Id] = 9m
        };
        var saved = await classroom.SaveStudentComponentScoresAsync(enrollment.Id, scoreMap);
        Assert.True(saved.Succeeded);

        var board = await scoreBoard.GetScoreBoardAsync("student@gmail.com");
        Assert.Equal(8.70m, board.Gpa10);
        Assert.Equal(4.00m, board.Gpa4);
        Assert.Equal("A", board.Rows.First().LetterGrade);
    }

    [Fact]
    public async Task Notifications_PostAndAbsentAutoNotifyAndTrackReadState()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var notifService = new NotificationService(ctx.Db);
        var classroom = new ClassroomService(ctx.Db, notifService);

        var studentUser = await ctx.Db.Users.FirstAsync(u => u.Email == "student@gmail.com");
        var teacherUser = await ctx.Db.Users.FirstAsync(u => u.Email == "teacher@gmail.com");
        var firstClass = await ctx.Db.SubjectClasses.FirstAsync();

        var initialUnread = await notifService.GetUnreadCountAsync(studentUser.Id, SystemRoles.Student, studentUser.Email);

        await classroom.AddPostAsync(firstClass.Id, teacherUser.Id, "Nhắc nộp bài tập lớn tuần này");
        await classroom.AddAbsentOrMakeupAsync(firstClass.Id, teacherUser.Id, DateTime.Today.AddDays(2), "Absent", "Hội thảo khoa");

        var afterUnread = await notifService.GetUnreadCountAsync(studentUser.Id, SystemRoles.Student, studentUser.Email);
        Assert.Equal(initialUnread + 2, afterUnread);

        await notifService.MarkAllAsReadAsync(studentUser.Id, SystemRoles.Student, studentUser.Email);
        var finalUnread = await notifService.GetUnreadCountAsync(studentUser.Id, SystemRoles.Student, studentUser.Email);
        Assert.Equal(0, finalUnread);
    }

    [Fact]
    public async Task OtpPasswordReset_GeneratesValidatesAndResetsPassword()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var otpService = new OtpPasswordResetService(ctx.Db, ctx.PasswordService);
        var (reqResult, otpCode) = await otpService.RequestOtpAsync("student@gmail.com");
        Assert.True(reqResult.Succeeded);
        Assert.NotNull(otpCode);

        var badOtp = await otpService.ResetPasswordWithOtpAsync("student@gmail.com", "000000", "newpass123");
        Assert.False(badOtp.Succeeded);

        var okReset = await otpService.ResetPasswordWithOtpAsync("student@gmail.com", otpCode!, "newpass123");
        Assert.True(okReset.Succeeded);

        var loginNew = await ctx.AuthService.LoginAsync(new LoginRequest { Email = "student@gmail.com", Password = "newpass123" });
        Assert.True(loginNew.Success);
    }

    [Fact]
    public async Task Attendance_PerPeriodMarkingNotifiesTargetStudentAndChecksTeacherOwnership()
    {
        using var ctx = new TestContext();
        await ctx.SeedDefaultsAsync();

        var notifService = new NotificationService(ctx.Db);
        var attendance = new AttendanceService(ctx.Db, notifService);

        var student = await ctx.Db.Students.FirstAsync(s => s.Email == "student@gmail.com");
        var studentUser = await ctx.Db.Users.FirstAsync(u => u.Email == "student@gmail.com");
        var teacherUser = await ctx.Db.Users.FirstAsync(u => u.Email == "teacher@gmail.com");
        var firstClass = await ctx.Db.SubjectClasses.OrderBy(c => c.Id).FirstAsync();

        var initialUnread = await notifService.GetUnreadCountAsync(studentUser.Id, SystemRoles.Student, studentUser.Email);

        // Wrong teacher cannot mark attendance
        var denied = await attendance.SaveClassPeriodAttendanceAsync(
            firstClass.Id,
            DateTime.Today,
            period: 1,
            [new AttendanceMarkInput(student.Id, AttendanceStatuses.Present, null)],
            teacherUser.Id,
            teacherEmailScope: "other@school.edu.vn");
        Assert.False(denied.Succeeded);

        // Assigned teacher marks Period 1 (Present) and Period 2 (Late) -> 2 separate period records & 2 targeted notifications
        var p1 = await attendance.SaveClassPeriodAttendanceAsync(
            firstClass.Id,
            DateTime.Today,
            period: 1,
            [new AttendanceMarkInput(student.Id, AttendanceStatuses.Present, "Đúng giờ")],
            teacherUser.Id,
            teacherEmailScope: "teacher@gmail.com");
        Assert.True(p1.Succeeded);

        var p2 = await attendance.SaveClassPeriodAttendanceAsync(
            firstClass.Id,
            DateTime.Today,
            period: 2,
            [new AttendanceMarkInput(student.Id, AttendanceStatuses.Late, "Trễ 10 phút")],
            teacherUser.Id,
            teacherEmailScope: "teacher@gmail.com");
        Assert.True(p2.Succeeded);

        var records = await attendance.GetForStudentEmailAsync("student@gmail.com", firstClass.Id);
        Assert.Equal(2, records.Count);
        Assert.Contains(records, r => r.Period == 1 && r.Status == AttendanceStatuses.Present);
        Assert.Contains(records, r => r.Period == 2 && r.Status == AttendanceStatuses.Late);

        var afterUnread = await notifService.GetUnreadCountAsync(studentUser.Id, SystemRoles.Student, studentUser.Email);
        Assert.Equal(initialUnread + 2, afterUnread);
    }
}
