using Microsoft.EntityFrameworkCore;
using VyshBuild.Contracts;
using VyshBuild.FileAnalysis;

const string ServiceName = "file-analysis";
const string StoreServiceName = "file-storing";

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Analysis") ?? "Data Source=analysis.db";
builder.Services.AddDbContext<AnalysisDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddSingleton<BuildAnalyzer>();
builder.Services.AddHttpClient<StoreClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:FileStoring:Url"] ?? "http://localhost:5001");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AnalysisDbContext>().Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = ServiceName }));

app.MapPost("/analyses", async (
        AnalyzeRequest request,
        StoreClient store,
        BuildAnalyzer analyzer,
        AnalysisDbContext db,
        CancellationToken ct) =>
    {
        if (request.FileId == Guid.Empty
            || string.IsNullOrWhiteSpace(request.FileName)
            || string.IsNullOrWhiteSpace(request.StudentName)
            || string.IsNullOrWhiteSpace(request.AssignmentId))
        {
            return Results.BadRequest(new ErrorDto(
                "Обязательные поля: fileId, fileName, studentName, assignmentId.", ServiceName));
        }

        byte[] content;
        try
        {
            content = await store.DownloadAsync(request.FileId, ct);
        }
        catch (StoreException ex)
        {
            return Results.Json(new ErrorDto(ex.Message, StoreServiceName), statusCode: ex.StatusCode);
        }

        var checks = analyzer.Analyze(content);

        var report = new BuildReport
        {
            Id = Guid.NewGuid(),
            FileId = request.FileId,
            FileName = request.FileName,
            StudentName = request.StudentName.Trim(),
            AssignmentId = request.AssignmentId.Trim(),
            SubmittedAt = request.SubmittedAt,
            AnalyzedAt = DateTime.UtcNow,
            IsSuccessful = BuildAnalyzer.IsSuccessful(checks),
            Checks = checks.ToList()
        };

        db.Reports.Add(report);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/reports/{report.Id}", report.ToDto());
    })
    .Produces<BuildReportDto>(StatusCodes.Status201Created)
    .Produces<ErrorDto>(StatusCodes.Status400BadRequest)
    .Produces<ErrorDto>(StatusCodes.Status404NotFound)
    .Produces<ErrorDto>(StatusCodes.Status503ServiceUnavailable);

app.MapGet("/reports/{id:guid}", async (Guid id, AnalysisDbContext db, CancellationToken ct) =>
    {
        var report = await db.Reports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
        return report is null
            ? Results.NotFound(new ErrorDto($"Отчёт {id} не найден.", ServiceName))
            : Results.Ok(report.ToDto());
    })
    .Produces<BuildReportDto>()
    .Produces<ErrorDto>(StatusCodes.Status404NotFound);

app.MapGet("/assignments/{assignmentId}/reports", async (
        string assignmentId,
        AnalysisDbContext db,
        CancellationToken ct) =>
    {
        var reports = await db.Reports
            .AsNoTracking()
            .Where(r => r.AssignmentId == assignmentId)
            .OrderByDescending(r => r.AnalyzedAt)
            .ToListAsync(ct);

        var dtos = reports.Select(r => r.ToDto()).ToList();
        var successful = dtos.Count(r => r.IsSuccessful);

        return Results.Ok(new AssignmentReportsDto(
            assignmentId, dtos.Count, successful, dtos.Count - successful, dtos));
    })
    .Produces<AssignmentReportsDto>();

app.Run();