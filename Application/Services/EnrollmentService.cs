using StudentManagement.Application.Models;
using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public sealed class EnrollmentService(
    IEnrollmentRepository enrollmentRepository,
    IStudentRepository studentRepository,
    ICourseRepository courseRepository) : IEnrollmentService
{
    public Task<IReadOnlyList<Enrollment>> GetAllAsync(CancellationToken cancellationToken = default) =>
        enrollmentRepository.GetAllAsync(cancellationToken);

    public Task<IReadOnlyList<Enrollment>> GetForStudentEmailAsync(string email, CancellationToken cancellationToken = default) =>
        enrollmentRepository.GetByStudentEmailAsync(email, cancellationToken);

    public Task<IReadOnlyList<Enrollment>> GetForInstructorEmailAsync(string email, CancellationToken cancellationToken = default) =>
        enrollmentRepository.GetByInstructorEmailAsync(email, cancellationToken);

    public Task<IReadOnlyList<Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default) =>
        enrollmentRepository.GetByStudentIdAsync(studentId, cancellationToken);

    public Task<IReadOnlyList<Enrollment>> GetByCourseIdAsync(int courseId, CancellationToken cancellationToken = default) =>
        enrollmentRepository.GetByCourseIdAsync(courseId, cancellationToken);

    public Task<Enrollment?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        enrollmentRepository.GetByIdAsync(id, cancellationToken);

    public async Task<OperationResult> EnrollAsync(CreateEnrollmentRequest request, CancellationToken cancellationToken = default)
    {
        var student = await studentRepository.GetByIdAsync(request.StudentId, cancellationToken);
        if (student is null)
        {
            return OperationResult.Fail("Sinh viên không tồn tại.");
        }

        var course = await courseRepository.GetByIdAsync(request.CourseId, cancellationToken);
        if (course is null)
        {
            return OperationResult.Fail("Học phần không tồn tại.");
        }

        if (await enrollmentRepository.ExistsAsync(request.StudentId, request.CourseId, cancellationToken))
        {
            return OperationResult.Fail("Sinh viên này đã được ghi danh vào học phần đã chọn.");
        }

        await enrollmentRepository.AddAsync(new Enrollment
        {
            StudentId = request.StudentId,
            CourseId = request.CourseId,
            EnrolledAt = DateTime.UtcNow,
            Status = EnrollmentStatuses.Active,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
        }, cancellationToken);

        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(int id, UpdateEnrollmentRequest request, string? instructorEmailScope = null, CancellationToken cancellationToken = default)
    {
        var enrollment = await enrollmentRepository.GetByIdAsync(id, cancellationToken);
        if (enrollment is null)
        {
            return OperationResult.Fail("Không tìm thấy bản ghi ghi danh.");
        }

        if (!string.IsNullOrWhiteSpace(instructorEmailScope))
        {
            var assignedEmail = enrollment.Course?.Instructor?.Email;
            if (!string.Equals(assignedEmail, instructorEmailScope, StringComparison.OrdinalIgnoreCase))
            {
                return OperationResult.Fail("Bạn chỉ có quyền chấm điểm và cập nhật học phần do mình phụ trách.");
            }
        }

        if (request.Score.HasValue && (request.Score.Value < 0 || request.Score.Value > 10))
        {
            return OperationResult.Fail("Điểm phải nằm trong khoảng từ 0 đến 10.");
        }

        if (!EnrollmentStatuses.IsValid(request.Status))
        {
            return OperationResult.Fail("Trạng thái ghi danh không hợp lệ.");
        }

        enrollment.Score = request.Score.HasValue ? Math.Round(request.Score.Value, 2) : null;
        enrollment.Status = EnrollmentStatuses.Normalize(request.Status);
        enrollment.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        enrollment.UpdatedAt = DateTime.UtcNow;

        await enrollmentRepository.UpdateAsync(enrollment, cancellationToken);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UnenrollAsync(int id, CancellationToken cancellationToken = default)
    {
        var enrollment = await enrollmentRepository.GetByIdAsync(id, cancellationToken);
        if (enrollment is null)
        {
            return OperationResult.Fail("Không tìm thấy bản ghi ghi danh.");
        }

        await enrollmentRepository.DeleteAsync(enrollment, cancellationToken);
        return OperationResult.Ok();
    }
}
