using Xunit;

namespace RepoSentry.Tests;

public sealed class RepositoryPolicyTests
{
    [Fact]
    public async Task Required_files_are_checked_relative_to_repository_root()
    {
        using var repo = new TemporaryRepository();
        repo.Write("README.md", "# Demo");
        repo.Write(".reposentry.json", """{"requiredFiles":["README.md","src/App.cs"]}""");

        var report = await RepositoryInspector.InspectAsync(repo.Root, runChecks: false);

        Assert.Contains(report.Checks, check => check.Name == "Required file: README.md" && check.Status == "pass");
        Assert.Contains(report.Checks, check => check.Name == "Required file: src/App.cs" && check.Status == "fail");
    }

    [Theory]
    [InlineData(".env.*", ".env.local")]
    [InlineData("secrets/**", "secrets/nested/key.pem")]
    public async Task Forbidden_path_globs_find_matching_files(string pattern, string filePath)
    {
        using var repo = new TemporaryRepository();
        repo.Write(filePath, "placeholder");
        repo.Write(".reposentry.json", $$"""{"forbiddenPaths":["{{pattern}}"]}""");

        var report = await RepositoryInspector.InspectAsync(repo.Root, runChecks: false);

        Assert.Contains(report.Checks, check => check.Name == "Forbidden paths" && check.Status == "fail");
    }

    [Fact]
    public async Task Policy_rejects_parent_directory_traversal()
    {
        using var repo = new TemporaryRepository();
        repo.Write(".reposentry.json", """{"requiredFiles":["../outside.txt"]}""");

        var report = await RepositoryInspector.InspectAsync(repo.Root, runChecks: false);

        Assert.Contains(report.Checks, check => check.Name == "Policy file" && check.Status == "fail");
    }

    [Fact]
    public async Task Policy_reports_malformed_json_as_a_failed_check()
    {
        using var repo = new TemporaryRepository();
        repo.Write(".reposentry.json", "{not-json");

        var report = await RepositoryInspector.InspectAsync(repo.Root, runChecks: false);

        Assert.Contains(report.Checks, check => check.Name == "Policy file" && check.Status == "fail");
    }

    [Fact]
    public async Task Policy_is_optional_for_repositories_without_a_policy_file()
    {
        using var repo = new TemporaryRepository();

        var report = await RepositoryInspector.InspectAsync(repo.Root, runChecks: false);

        Assert.DoesNotContain(report.Checks, check => check.Name == "Policy file");
    }

    private sealed class TemporaryRepository : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"reposentry-tests-{Guid.NewGuid():N}");

        public void Write(string relativePath, string content)
        {
            var fullPath = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, content);
        }

        public void Dispose()
        {
            if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
        }
    }
}
