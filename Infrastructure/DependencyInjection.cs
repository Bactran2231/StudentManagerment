using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StudentManagement.Application;
using StudentManagement.Application.Models;
using StudentManagement.Application.Repositories;
using StudentManagement.Application.Services;
using StudentManagement.Infrastructure.Persistence;
using StudentManagement.Infrastructure.Repositories;
using StudentManagement.Infrastructure.Security;

namespace StudentManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddStudentManagement(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("The DefaultConnection connection string is missing.");

        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IInstructorRepository, InstructorRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();

        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("The Jwt configuration section is missing.");

        if (string.IsNullOrWhiteSpace(jwtOptions.Key) || Encoding.UTF8.GetByteCount(jwtOptions.Key) < 32)
        {
            throw new InvalidOperationException("Jwt:Key must be configured and at least 32 bytes long.");
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key));

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var authHeader = context.Request.Headers.Authorization.ToString();
                        if (!string.IsNullOrWhiteSpace(authHeader) &&
                            authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                        {
                            return Task.CompletedTask;
                        }

                        if (context.Request.Cookies.TryGetValue(AuthDefaults.JwtCookieName, out var cookieToken) &&
                            !string.IsNullOrWhiteSpace(cookieToken))
                        {
                            context.Token = cookieToken;
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        if (!int.TryParse(userIdValue, out var userId))
                        {
                            context.Fail("Invalid user identifier claim.");
                            return;
                        }

                        var userRepository = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                        var user = await userRepository.GetByIdAsync(userId, context.HttpContext.RequestAborted);
                        if (user is null || !user.IsActive || user.Role is null)
                        {
                            context.Fail("User account is inactive or no longer exists.");
                            return;
                        }

                        if (context.Principal?.Identity is ClaimsIdentity identity)
                        {
                            foreach (var existingRoleClaim in identity.FindAll(ClaimTypes.Role).ToList())
                            {
                                identity.RemoveClaim(existingRoleClaim);
                            }

                            foreach (var existingNameClaim in identity.FindAll(ClaimTypes.Name).ToList())
                            {
                                identity.RemoveClaim(existingNameClaim);
                            }

                            foreach (var existingPermissionClaim in identity.FindAll("permission").ToList())
                            {
                                identity.RemoveClaim(existingPermissionClaim);
                            }

                            identity.AddClaim(new Claim(ClaimTypes.Name, user.FullName));
                            identity.AddClaim(new Claim(ClaimTypes.Role, user.Role.Name));

                            var permissions = string.Equals(user.Role.Name, Domain.Constants.SystemRoles.Admin, StringComparison.OrdinalIgnoreCase)
                                ? Domain.Constants.Permissions.All.Select(p => p.Key)
                                : Domain.Constants.Permissions.Parse(user.Role.Permissions);

                            foreach (var permission in permissions)
                            {
                                identity.AddClaim(new Claim("permission", permission));
                            }
                        }
                    },
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        context.Response.Cookies.Delete(AuthDefaults.JwtCookieName);

                        if (IsApiRequest(context.Request))
                        {
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return context.Response.WriteAsJsonAsync(new
                            {
                                message = "Phiên đăng nhập không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập."
                            });
                        }

                        var returnUrl = context.Request.Path + context.Request.QueryString;
                        var loginUrl = string.IsNullOrEmpty(returnUrl) || returnUrl == "/"
                            ? "/Auth/Login"
                            : $"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}";
                        context.Response.Redirect(loginUrl);
                        return Task.CompletedTask;
                    },
                    OnForbidden = context =>
                    {
                        if (IsApiRequest(context.Request))
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            return context.Response.WriteAsJsonAsync(new
                            {
                                message = "Bạn không có quyền thực hiện thao tác này."
                            });
                        }

                        context.Response.Redirect("/Auth/AccessDenied");
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        services.AddApplicationServices();
        return services;
    }

    private static bool IsApiRequest(HttpRequest request) =>
        request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) ||
        request.Headers.Accept.Any(a => a?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true);
}
