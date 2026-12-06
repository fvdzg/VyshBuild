using Microsoft.AspNetCore.Mvc;
using VyshBuild.Contracts;
using VyshBuild.FileStoring;

const string ServiceName = "file-storing";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<FileStorage>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = ServiceName }));
app.MapPost("/files", async (
        [FromForm] string? studentName,
        [FromForm] string? assignmentId,
        IFormFile? file,
        FileStorage storage) =>
    {
        if (file is null || string.IsNullOrWhiteSpace(studentName) || string.IsNullOrWhiteSpace(assignmentId))
        {
            return Results.BadRequest(new ErrorDto(
                "Обязательные поля: studentName, assignmentId, file.", ServiceName));
        }

        var stored = await storage.SaveAsync(file, studentName.Trim(), assignmentId.Trim());
        return Results.Created($"/files/{stored.Id}", stored);
    })
    .DisableAntiforgery()
    .Produces<StoredFileDto>(StatusCodes.Status201Created)
    .Produces<ErrorDto>(StatusCodes.Status400BadRequest);

app.MapGet("/files/{id:guid}", async (Guid id, FileStorage storage) =>
    {
        var meta = await storage.GetMetadataAsync(id);
        return meta is null
            ? Results.NotFound(new ErrorDto($"Файл {id} не найден.", ServiceName))
            : Results.Ok(meta);
    })
    .Produces<StoredFileDto>()
    .Produces<ErrorDto>(StatusCodes.Status404NotFound);

app.MapGet("/files/{id:guid}/content", async (Guid id, FileStorage storage) =>
    {
        var meta = await storage.GetMetadataAsync(id);
        var content = storage.OpenContent(id);
        if (meta is null || content is null)
        {
            return Results.NotFound(new ErrorDto($"Файл {id} не найден.", ServiceName));
        }

        return Results.File(content, "application/octet-stream", meta.FileName);
    })
    .Produces(StatusCodes.Status200OK)
    .Produces<ErrorDto>(StatusCodes.Status404NotFound);

app.Run();