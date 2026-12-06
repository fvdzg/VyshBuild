using System.IO.Compression;

namespace VyshBuild.FileAnalysis;

public class BuildAnalyzer
{
    public const string NotEmptyCheck = "Файл не пустой";
    public const string ZipCheck = "Корректный zip-архив";
    public const string BuildFileCheck = "Файл сборки проекта";
    public const string SourcesCheck = "Исходный код";
    public const string CleanCheck = "Нет служебных папок";
    public const string ReadmeCheck = "README";

    private static readonly HashSet<string> BuildFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "pom.xml", "build.gradle", "build.gradle.kts", "package.json", "CMakeLists.txt",
        "Makefile", "go.mod", "Cargo.toml", "pyproject.toml", "requirements.txt"
    };

    private static readonly HashSet<string> BuildFileExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".sln", ".slnx", ".csproj"
    };

    private static readonly HashSet<string> SourceExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".java", ".kt", ".py", ".js", ".ts", ".cpp", ".c", ".h", ".hpp", ".go", ".rs"
    };

    private static readonly HashSet<string> ForbiddenFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", "node_modules", ".git", ".vs"
    };

    public IReadOnlyList<BuildCheck> Analyze(byte[] content)
    {
        var paths = ReadFilePaths(content);

        var buildFiles = (paths ?? new List<string>())
            .Where(p => IsBuildFile(GetFileName(p)))
            .ToList();

        var sourceCount = (paths ?? new List<string>())
            .Count(p => SourceExtensions.Contains(Path.GetExtension(p)));

        var forbidden = (paths ?? new List<string>())
            .SelectMany(GetFolders)
            .Where(ForbiddenFolders.Contains)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var hasReadme = (paths ?? new List<string>())
            .Any(p => GetFileName(p).StartsWith("readme", StringComparison.OrdinalIgnoreCase));

        return new List<BuildCheck>
        {
            Check(NotEmptyCheck, true, content.Length > 0,
                $"Размер файла: {content.Length} байт.",
                "Файл пустой (0 байт)."),
            Check(ZipCheck, true, paths is not null,
                "Архив открывается.",
                "Файл не является корректным zip-архивом."),
            Check(BuildFileCheck, true, buildFiles.Count > 0,
                $"Найдено: {string.Join(", ", buildFiles.Take(3))}.",
                "Не найден файл сборки (.sln, .csproj, pom.xml, package.json, Makefile и т. п.)."),
            Check(SourcesCheck, true, sourceCount > 0,
                $"Файлов с исходным кодом: {sourceCount}.",
                "Файлы с исходным кодом не найдены."),
            Check(CleanCheck, false, forbidden.Count == 0,
                "Служебных папок (bin, obj, node_modules, .git) нет.",
                $"В архиве есть служебные папки: {string.Join(", ", forbidden)}."),
            Check(ReadmeCheck, false, hasReadme,
                "README найден.",
                "README не найден.")
        };
    }

    public static bool IsSuccessful(IEnumerable<BuildCheck> checks)
    {
        return checks.All(c => c.Passed || !c.Required);
    }

    private static BuildCheck Check(string name, bool required, bool passed, string okMessage, string failMessage)
    {
        return new BuildCheck
        {
            Name = name,
            Required = required,
            Passed = passed,
            Message = passed ? okMessage : failMessage
        };
    }

    private static List<string>? ReadFilePaths(byte[] content)
    {
        try
        {
            using var stream = new MemoryStream(content);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            return zip.Entries
                .Select(e => e.FullName.Replace('\\', '/'))
                .Where(p => !p.EndsWith('/'))
                .ToList();
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException)
        {
            return null;
        }
    }

    private static bool IsBuildFile(string fileName)
    {
        return BuildFileNames.Contains(fileName) || BuildFileExtensions.Contains(Path.GetExtension(fileName));
    }

    private static string GetFileName(string path)
    {
        return path[(path.LastIndexOf('/') + 1)..];
    }

    private static string[] GetFolders(string path)
    {
        return path.Split('/')[..^1];
    }
}