namespace VyshBuild.Contracts;

public record StoredFileDto(
    Guid Id,
    string FileName,
    long Size,
    string StudentName,
    string AssignmentId,
    DateTime UploadedAt);

public record AnalyzeRequest(
    Guid FileId,
    string FileName,
    string StudentName,
    string AssignmentId,
    DateTime SubmittedAt);

public record BuildCheckDto(
    string Name,
    bool Passed,
    bool Required,
    string Message);

public record BuildReportDto(
    Guid Id,
    Guid FileId,
    string FileName,
    string StudentName,
    string AssignmentId,
    DateTime SubmittedAt,
    DateTime AnalyzedAt,
    bool IsSuccessful,
    string Status,
    IReadOnlyList<BuildCheckDto> Checks);

public record AssignmentReportsDto(
    string AssignmentId,
    int Total,
    int Successful,
    int Failed,
    IReadOnlyList<BuildReportDto> Reports);

public record SubmissionResultDto(
    StoredFileDto File,
    BuildReportDto Report);

public record ErrorDto(
    string Error,
    string? Service = null,
    string? Details = null);

public static class BuildStatus
{
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
}