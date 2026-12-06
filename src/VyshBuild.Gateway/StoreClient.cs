using VyshBuild.Contracts;

namespace VyshBuild.Gateway;

public class StoreClient
{
    private const string Service = "file-storing";

    private readonly HttpClient _http;

    public StoreClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<StoredFileDto> UploadAsync(
        IFormFile file,
        string studentName,
        string assignmentId,
        CancellationToken ct)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(studentName), "studentName" },
            { new StringContent(assignmentId), "assignmentId" },
            { new StreamContent(file.OpenReadStream()), "file", file.FileName }
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "files") { Content = form };

        using var response = await DownstreamCaller.SendAsync(_http, request, Service, ct);
        return await DownstreamCaller.ReadJsonAsync<StoredFileDto>(response, Service, ct);
    }

    public async Task<(Stream Content, string FileName)> DownloadAsync(Guid id, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"files/{id}/content");

        var response = await DownstreamCaller.SendAsync(_http, request, Service, ct);

        var disposition = response.Content.Headers.ContentDisposition;
        var fileName = disposition?.FileNameStar ?? disposition?.FileName?.Trim('"') ?? $"{id}.bin";

        var stream = await response.Content.ReadAsStreamAsync(ct);
        return (stream, fileName);
    }
}