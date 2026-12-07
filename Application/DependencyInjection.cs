using Microsoft.Extensions.DependencyInjection;
using StudentManagement.Application.Services;

namespace StudentManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ILinkedProfileService, LinkedProfileService>();
        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<IInstructorService, InstructorService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        services.AddScoped<ICourseRegistryService, CourseRegistryService>();
        services.AddScoped<IClassroomService, ClassroomService>();
        services.AddScoped<IScoreBoardService, ScoreBoardService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IOtpPasswordResetService, OtpPasswordResetService>();
        return services;
    }
}
