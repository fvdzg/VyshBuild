namespace VyshBuild.Gateway;

public class DownstreamException : Exception
{
    public string Service { get; }
    public int StatusCode { get; }
    public string? Details { get; }

    public DownstreamException(string service, int statusCode, string message, string? details = null)
        : base(message)
    {
        Service = service;
        StatusCode = statusCode;
        Details = details;
    }
}