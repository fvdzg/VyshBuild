using System.Text.Json;
using VyshBuild.Contracts;

namespace VyshBuild.Gateway;

public static class DownstreamCaller
{
    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient http,
        HttpRequestMessage request,
        string service,
        CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new DownstreamException(
                service,
                StatusCodes.Status503ServiceUnavailable,
                $"Сервис {service} недоступен.");
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        var error = await CreateExceptionAsync(service, response, ct);
        response.Dispose();
        throw error;
    }

    public static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, string service, CancellationToken ct)
    {
        try
        {
            var result = await response.Content.ReadFromJsonAsync<T>(ct);
            if (result is not null)
            {
                return result;
            }
        }
        catch (JsonException)
        {
        }

        throw new DownstreamException(
            service,
            StatusCodes.Status502BadGateway,
            $"Сервис {service} вернул некорректный ответ.");
    }

    private static async Task<DownstreamException> CreateExceptionAsync(
        string service,
        HttpResponseMessage response,
        CancellationToken ct)
    {
        var status = (int)response.StatusCode;

        ErrorDto? error = null;
        try
        {
            error = await response.Content.ReadFromJsonAsync<ErrorDto>(ct);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
        }

        if (status >= 500 && status != StatusCodes.Status503ServiceUnavailable)
        {
            return new DownstreamException(
                service,
                StatusCodes.Status502BadGateway,
                $"Сервис {service} вернул внутреннюю ошибку ({status}).");
        }

        return new DownstreamException(
            error?.Service ?? service,
            status,
            error?.Error ?? $"Сервис {service} вернул ошибку {status}.");
    }
}