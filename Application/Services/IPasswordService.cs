using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public interface IPasswordService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string password);
}

