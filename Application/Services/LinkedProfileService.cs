using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public sealed class LinkedProfileService(
    IStudentRepository studentRepository,
    IInstructorRepository instructorRepository) : ILinkedProfileService
{
    public async Task EnsureLinkedProfileAsync(User user, string roleName, CancellationToken cancellationToken = default)
    {
        if (string.Equals(roleName, SystemRoles.Student, StringComparison.OrdinalIgnoreCase))
        {
            if (!await studentRepository.ExistsByEmailAsync(user.Email, cancellationToken: cancellationToken))
            {
                await CreateStudentProfileAsync(user, null, cancellationToken);
            }
        }
        else if ((string.Equals(roleName, SystemRoles.Teacher, StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(roleName, "Instructor", StringComparison.OrdinalIgnoreCase)) &&
                 !await instructorRepository.ExistsByEmailAsync(user.Email, cancellationToken: cancellationToken))
        {
            await instructorRepository.AddAsync(new Instructor
            {
                FullName = user.FullName,
                Email = user.Email,
                Department = "Chưa phân công"
            }, cancellationToken);
        }
    }

    public async Task<Student> EnsureStudentProfileWithPhoneAsync(User user, string phoneNumber, CancellationToken cancellationToken = default)
    {
        var existing = await studentRepository.GetByEmailAsync(user.Email, cancellationToken);
        if (existing is not null)
        {
            existing.PhoneNumber = phoneNumber.Trim();
            if (!string.IsNullOrWhiteSpace(user.FullName))
            {
                existing.FullName = user.FullName;
            }
            await studentRepository.UpdateAsync(existing, cancellationToken);
            return existing;
        }

        return await CreateStudentProfileAsync(user, phoneNumber.Trim(), cancellationToken);
    }

    public async Task<Instructor> EnsureTeacherProfileWithPhoneAsync(User user, string phoneNumber, string? department = null, CancellationToken cancellationToken = default)
    {
        var all = await instructorRepository.GetAllAsync(cancellationToken);
        var existing = all.FirstOrDefault(i => string.Equals(i.Email, user.Email, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            var tracked = await instructorRepository.GetByIdAsync(existing.Id, cancellationToken) ?? existing;
            tracked.PhoneNumber = phoneNumber.Trim();
            if (!string.IsNullOrWhiteSpace(department))
            {
                tracked.Department = department.Trim();
            }
            await instructorRepository.UpdateAsync(tracked, cancellationToken);
            return tracked;
        }

        var teacher = new Instructor
        {
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = phoneNumber.Trim(),
            Department = string.IsNullOrWhiteSpace(department) ? "Chưa phân công" : department.Trim()
        };
        await instructorRepository.AddAsync(teacher, cancellationToken);
        return teacher;
    }

    private async Task<Student> CreateStudentProfileAsync(User user, string? phoneNumber, CancellationToken cancellationToken)
    {
        var number = (await studentRepository.GetAllAsync(cancellationToken)).Count + 1;
        var code = $"SV{number:D3}";
        while (await studentRepository.ExistsByStudentCodeAsync(code, cancellationToken: cancellationToken))
        {
            number++;
            code = $"SV{number:D3}";
        }

        var student = new Student
        {
            StudentCode = code,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
            EnrolledOn = DateTime.Today
        };
        await studentRepository.AddAsync(student, cancellationToken);
        return student;
    }
}
