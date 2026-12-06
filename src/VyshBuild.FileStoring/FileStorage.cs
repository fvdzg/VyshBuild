using System.Text.Json;
using VyshBuild.Contracts;

namespace VyshBuild.FileStoring;

public class FileStorage
{
    private const string ContentFileName = "content.bin";
    private const string MetaFileName = "meta.json";
    private readonly string _root;
    public FileStorage(IConfiguration configuration)
    {
        _root = Path.GetFullPath(configuration["Storage:Path"] ?? "storage");
        Directory.CreateDirectory(_root);
    }

    public async Task<StoredFileDto> SaveAsync(IFormFile file, string studentName, string assignmentId)
    {
        var id = Guid.NewGuid();
        var dir = Path.Combine(_root, id.ToString());
        Directory.CreateDirectory(dir);

        await using (var target = File.Create(Path.Combine(dir, ContentFileName)))
        {
            await file.CopyToAsync(target);
        }

        var fileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        var meta = new StoredFileDto(id, fileName, file.Length, studentName, assignmentId, DateTime.UtcNow);

        await File.WriteAllTextAsync(Path.Combine(dir, MetaFileName), JsonSerializer.Serialize(meta));
        return meta;
    }

    public async Task<StoredFileDto?> GetMetadataAsync(Guid id)
    {
        var path = Path.Combine(_root, id.ToString(), MetaFileName);
        if (!File.Exists(path))
        {
            return null;
        }
        var json = await File.ReadAllTextAsync(path);
        return JsonSerializer.Deserialize<StoredFileDto>(json);
    }

    public Stream? OpenContent(Guid id)
    {
        var path = Path.Combine(_root, id.ToString(), ContentFileName);
        return File.Exists(path) ? File.OpenRead(path) : null;
    }
}