using VyshBuild.Contracts;

namespace VyshBuild.Gateway;

public class AnalysisClient
{
    private const string Service = "file-analysis";

    private readonly HttpClient _http;

    public AnalysisClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<BuildReportDto> AnalyzeAsync(AnalyzeRequest analyzeRequest, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "analyses")
        {
            Content = JsonContent.Create(analyzeRequest)
        };

        using var response = await DownstreamCaller.SendAsync(_http, request, Service, ct);
        return await DownstreamCaller.ReadJsonAsync<BuildReportDto>(response, Service, ct);
    }

    public async Task<BuildReportDto> GetReportAsync(Guid id, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"reports/{id}");

        using var response = await DownstreamCaller.SendAsync(_http, request, Service, ct);
        return await DownstreamCaller.ReadJsonAsync<BuildReportDto>(response, Service, ct);
    }

    public async Task<AssignmentReportsDto> GetAssignmentReportsAsync(string assignmentId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"assignments/{Uri.EscapeDataString(assignmentId)}/reports");

        using var response = await DownstreamCaller.SendAsync(_http, request, Service, ct);
        return await DownstreamCaller.ReadJsonAsync<AssignmentReportsDto>(response, Service, ct);
    }
}