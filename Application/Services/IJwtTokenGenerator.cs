using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user, string roleName);
}

