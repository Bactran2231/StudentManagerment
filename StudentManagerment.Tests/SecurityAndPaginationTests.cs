using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using StudentManagement.Application.Models;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;
using StudentManagement.Security;
using Xunit;

namespace StudentManagerment.Tests;

public sealed class SecurityAndPaginationTests
{
    [Fact]
    public void ProtectedRouteAttribute_GrantsAccessBasedOnPermissionClaimsForCustomRole()
    {
        var customUser = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "10"),
            new Claim(ClaimTypes.Role, "TeachingAssistant"),
            new Claim("permission", Permissions.StudentsView)
        ], "Bearer"));

        var allowContext = CreateAuthorizationContext(customUser);
        new ProtectedRouteAttribute { Permission = Permissions.StudentsView }.OnAuthorization(allowContext);
        Assert.Null(allowContext.Result);

        var denyContext = CreateAuthorizationContext(customUser);
        new ProtectedRouteAttribute { Permission = Permissions.StudentsManage }.OnAuthorization(denyContext);
        Assert.IsType<ForbidResult>(denyContext.Result);
    }

    [Fact]
    public void JwtTokenGenerator_IncludesRolePermissionsInJwtClaims()
    {
        var generator = TestDbHelper.CreateJwtTokenGenerator();
        var user = new User
        {
            Id = 5,
            FullName = "Trợ giảng",
            Email = "ta@school.edu.vn",
            Role = new Role
            {
                Id = 4,
                Name = "TeachingAssistant",
                Permissions = $"{Permissions.StudentsView},{Permissions.EnrollmentsGrade}"
            }
        };

        var (token, _) = generator.GenerateToken(user, "TeachingAssistant");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var permissionClaims = jwt.Claims.Where(c => c.Type == "permission").Select(c => c.Value).ToList();

        Assert.Contains(Permissions.StudentsView, permissionClaims);
        Assert.Contains(Permissions.EnrollmentsGrade, permissionClaims);
        Assert.DoesNotContain(Permissions.UsersManage, permissionClaims);
    }

    [Fact]
    public void PagedResult_ClampsPageAndCalculatesMetadataCorrectly()
    {
        var items = Enumerable.Range(1, 25).ToList();

        var page2 = PagedResult<int>.Create(items, page: 2, pageSize: 10, search: "test");
        Assert.Equal(2, page2.Page);
        Assert.Equal(3, page2.TotalPages);
        Assert.Equal(25, page2.TotalCount);
        Assert.True(page2.HasPrevious);
        Assert.True(page2.HasNext);
        Assert.Equal(Enumerable.Range(11, 10), page2.Items);

        var clamped = PagedResult<int>.Create(items, page: 99, pageSize: 10);
        Assert.Equal(3, clamped.Page);
        Assert.Equal(5, clamped.Items.Count);
        Assert.False(clamped.HasNext);
    }

    private static AuthorizationFilterContext CreateAuthorizationContext(ClaimsPrincipal user)
    {
        var httpContext = new DefaultHttpContext { User = user };
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        return new AuthorizationFilterContext(actionContext, []);
    }
}
