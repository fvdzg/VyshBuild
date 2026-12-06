using System.Net;

namespace VyshBuild.FileAnalysis;

public class StoreException : Exception
{
    public int StatusCode { get; }

    public StoreException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class StoreClient
{
    private readonly HttpClient _http;

    public StoreClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<byte[]> DownloadAsync(Guid fileId, CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync($"files/{fileId}/content", ct);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new StoreException(StatusCodes.Status404NotFound, $"Файл {fileId} не найден в хранилище.");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new StoreException(
                    StatusCodes.Status502BadGateway,
                    $"Сервис хранения вернул ошибку {(int)response.StatusCode}.");
            }

            return await response.Content.ReadAsByteArrayAsync(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new StoreException(StatusCodes.Status503ServiceUnavailable, "Сервис хранения недоступен.");
        }
    }
}