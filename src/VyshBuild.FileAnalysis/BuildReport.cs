using VyshBuild.Contracts;

namespace VyshBuild.FileAnalysis;

public class BuildReport
{
    public Guid Id { get; set; }
    public Guid FileId { get; set; }
    public string FileName { get; set; } = "";
    public string StudentName { get; set; } = "";
    public string AssignmentId { get; set; } = "";
    public DateTime SubmittedAt { get; set; }
    public DateTime AnalyzedAt { get; set; }
    public bool IsSuccessful { get; set; }
    public List<BuildCheck> Checks { get; set; } = new();

    public string Status => IsSuccessful ? BuildStatus.Succeeded : BuildStatus.Failed;

    public BuildReportDto ToDto() => new(
        Id,
        FileId,
        FileName,
        StudentName,
        AssignmentId,
        SubmittedAt,
        AnalyzedAt,
        IsSuccessful,
        Status,
        Checks.Select(c => c.ToDto()).ToList());
}

public class BuildCheck
{
    public string Name { get; set; } = "";
    public bool Passed { get; set; }
    public bool Required { get; set; }
    public string Message { get; set; } = "";

    public BuildCheckDto ToDto() => new(Name, Passed, Required, Message);
}