namespace StudentManagement.Domain.Constants;

public static class EnrollmentStatuses
{
    public const string Active = "Active";
    public const string Completed = "Completed";
    public const string Dropped = "Dropped";

    public static readonly IReadOnlyList<(string Value, string Label)> All =
    [
        (Active, "Đang học"),
        (Completed, "Hoàn thành"),
        (Dropped, "Đã hủy")
    ];

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) &&
        All.Any(s => string.Equals(s.Value, status.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string? status) =>
        All.FirstOrDefault(s => string.Equals(s.Value, status?.Trim(), StringComparison.OrdinalIgnoreCase)).Value
        ?? Active;

    public static string GetLabel(string? status) =>
        All.FirstOrDefault(s => string.Equals(s.Value, status?.Trim(), StringComparison.OrdinalIgnoreCase)).Label
        ?? "Đang học";
}
