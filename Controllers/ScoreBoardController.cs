using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Services;
using StudentManagement.Infrastructure.Persistence;
using StudentManagement.Security;

namespace StudentManagement.Controllers;

[ProtectedRoute]
public sealed class ScoreBoardController(
    ApplicationDbContext db,
    IScoreBoardService scoreBoardService) : Controller
{
    public async Task<IActionResult> Index(int? semesterId = null, string? studentEmail = null, CancellationToken cancellationToken = default)
    {
        var email = !string.IsNullOrWhiteSpace(studentEmail) && User.HasPermission(Domain.Constants.Permissions.StudentsView)
            ? studentEmail.Trim()
            : User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        var semesters = await db.Semesters.AsNoTracking().OrderByDescending(s => s.StartDate).ToListAsync(cancellationToken);
        var summary = await scoreBoardService.GetScoreBoardAsync(email, semesterId, cancellationToken);

        ViewBag.Semesters = semesters;
        ViewBag.SelectedSemesterId = semesterId;
        ViewBag.TargetEmail = email;
        return View(summary);
    }

    public async Task<IActionResult> ExportCsv(int? semesterId = null, string? studentEmail = null, CancellationToken cancellationToken = default)
    {
        var email = !string.IsNullOrWhiteSpace(studentEmail) && User.HasPermission(Domain.Constants.Permissions.StudentsView)
            ? studentEmail.Trim()
            : User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        var summary = await scoreBoardService.GetScoreBoardAsync(email, semesterId, cancellationToken);
        var sb = new StringBuilder();
        sb.AppendLine("HocKy,MaMon,TenMon,MaLop,TinChi,DiemHe10,DiemChu,DiemHe4,TrangThai");
        foreach (var row in summary.Rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(row.SemesterLabel),
                Csv(row.CourseCode),
                Csv(row.CourseName),
                Csv(row.ClassCode ?? ""),
                row.Credits,
                row.FinalScore10?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                Csv(row.LetterGrade),
                row.GradePoint4?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                Csv(row.Status)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"BangDiem_{summary.Student?.StudentCode ?? "Student"}_{DateTime.Now:yyyyMMdd}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    private static string Csv(string value) =>
        $"\"{value.Replace("\"", "\"\"")}\"";
}
