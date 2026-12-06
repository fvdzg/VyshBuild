using Microsoft.AspNetCore.Mvc;
using VyshBuild.Contracts;
using VyshBuild.Gateway;

const string ServiceName = "gateway";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient<StoreClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:FileStoring:Url"] ?? "http://localhost:5001");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<AnalysisClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:FileAnalysis:Url"] ?? "http://localhost:5002");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (DownstreamException ex)
    {
        context.Response.StatusCode = ex.StatusCode;
        await context.Response.WriteAsJsonAsync(new ErrorDto(ex.Message, ex.Service, ex.Details));
    }
});

app.UseSwagger();
app.UseSwaggerUI();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = ServiceName }));

app.MapPost("/submissions", async (
        [FromForm] string? studentName,
        [FromForm] string? assignmentId,
        IFormFile? file,
        StoreClient store,
        AnalysisClient analysis,
        CancellationToken ct) =>
    {
        if (file is null || string.IsNullOrWhiteSpace(studentName) || string.IsNullOrWhiteSpace(assignmentId))
        {
            return Results.BadRequest(new ErrorDto(
                "Обязательные поля: studentName, assignmentId, file.", ServiceName));
        }

        var stored = await store.UploadAsync(file, studentName.Trim(), assignmentId.Trim(), ct);

        BuildReportDto report;
        try
        {
            var request = new AnalyzeRequest(
                stored.Id, stored.FileName, stored.StudentName, stored.AssignmentId, stored.UploadedAt);
            report = await analysis.AnalyzeAsync(request, ct);
        }
        catch (DownstreamException ex)
        {
            throw new DownstreamException(
                ex.Service,
                ex.StatusCode,
                ex.Message,
                $"Файл сохранён (fileId: {stored.Id}), но анализ не выполнен.");
        }

        return Results.Created($"/reports/{report.Id}", new SubmissionResultDto(stored, report));
    })
    .DisableAntiforgery()
    .Produces<SubmissionResultDto>(StatusCodes.Status201Created)
    .Produces<ErrorDto>(StatusCodes.Status400BadRequest)
    .Produces<ErrorDto>(StatusCodes.Status502BadGateway)
    .Produces<ErrorDto>(StatusCodes.Status503ServiceUnavailable);

app.MapGet("/reports/{id:guid}", async (Guid id, AnalysisClient analysis, CancellationToken ct) =>
        Results.Ok(await analysis.GetReportAsync(id, ct)))
    .Produces<BuildReportDto>()
    .Produces<ErrorDto>(StatusCodes.Status404NotFound)
    .Produces<ErrorDto>(StatusCodes.Status503ServiceUnavailable);

app.MapGet("/assignments/{assignmentId}/reports", async (
        string assignmentId,
        AnalysisClient analysis,
        CancellationToken ct) =>
        Results.Ok(await analysis.GetAssignmentReportsAsync(assignmentId, ct)))
    .Produces<AssignmentReportsDto>()
    .Produces<ErrorDto>(StatusCodes.Status503ServiceUnavailable);

app.MapGet("/files/{id:guid}", async (Guid id, StoreClient store, CancellationToken ct) =>
    {
        var (content, fileName) = await store.DownloadAsync(id, ct);
        return Results.File(content, "application/octet-stream", fileName);
    })
    .Produces(StatusCodes.Status200OK)
    .Produces<ErrorDto>(StatusCodes.Status404NotFound)
    .Produces<ErrorDto>(StatusCodes.Status503ServiceUnavailable);

app.Run();