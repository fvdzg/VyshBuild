using System.IO.Compression;
using System.Text;
using VyshBuild.FileAnalysis;
using Xunit;

namespace VyshBuild.Tests;

public class BuildAnalyzerTests
{
    private readonly BuildAnalyzer _analyzer = new();

    private static byte[] CreateZip(params string[] paths)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var path in paths)
            {
                var entry = zip.CreateEntry(path);
                using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                writer.Write("content");
            }
        }

        return stream.ToArray();
    }

    private static BuildCheck Get(IEnumerable<BuildCheck> checks, string name)
    {
        return checks.Single(c => c.Name == name);
    }

    [Fact]
    public void ValidProject_PassesAllChecks()
    {
        var content = CreateZip("App/App.csproj", "App/Program.cs", "README.md");

        var checks = _analyzer.Analyze(content);

        Assert.All(checks, c => Assert.True(c.Passed));
        Assert.True(BuildAnalyzer.IsSuccessful(checks));
    }

    [Fact]
    public void EmptyFile_Fails()
    {
        var checks = _analyzer.Analyze(Array.Empty<byte>());

        Assert.False(Get(checks, BuildAnalyzer.NotEmptyCheck).Passed);
        Assert.False(BuildAnalyzer.IsSuccessful(checks));
    }

    [Fact]
    public void NotAZip_Fails()
    {
        var checks = _analyzer.Analyze(Encoding.UTF8.GetBytes("hello"));

        Assert.False(Get(checks, BuildAnalyzer.ZipCheck).Passed);
        Assert.False(BuildAnalyzer.IsSuccessful(checks));
    }

    [Fact]
    public void NoBuildFile_Fails()
    {
        var content = CreateZip("Program.cs", "README.md");

        var checks = _analyzer.Analyze(content);

        Assert.False(Get(checks, BuildAnalyzer.BuildFileCheck).Passed);
        Assert.False(BuildAnalyzer.IsSuccessful(checks));
    }

    [Fact]
    public void NoSources_Fails()
    {
        var content = CreateZip("App.csproj", "README.md");

        var checks = _analyzer.Analyze(content);

        Assert.False(Get(checks, BuildAnalyzer.SourcesCheck).Passed);
        Assert.False(BuildAnalyzer.IsSuccessful(checks));
    }

    [Fact]
    public void BuildFolders_AreOnlyWarning()
    {
        var content = CreateZip("App.csproj", "Program.cs", "README.md", "bin/Debug/app.dll");

        var checks = _analyzer.Analyze(content);

        var clean = Get(checks, BuildAnalyzer.CleanCheck);
        Assert.False(clean.Passed);
        Assert.False(clean.Required);
        Assert.True(BuildAnalyzer.IsSuccessful(checks));
    }

    [Fact]
    public void MissingReadme_IsOnlyWarning()
    {
        var content = CreateZip("App.csproj", "Program.cs");

        var checks = _analyzer.Analyze(content);

        var readme = Get(checks, BuildAnalyzer.ReadmeCheck);
        Assert.False(readme.Passed);
        Assert.False(readme.Required);
        Assert.True(BuildAnalyzer.IsSuccessful(checks));
    }
}