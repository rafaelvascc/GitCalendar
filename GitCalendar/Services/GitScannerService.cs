using System.IO;
using GitCalendar.Models;
using LibGit2Sharp;

namespace GitCalendar.Services;

public class GitScannerService
{
    public Task<List<string>> ScanForReposAsync(string rootPath, CancellationToken ct = default)
        => Task.Run(() => ScanForReposCore(rootPath, ct), ct);

    public Task<List<string>> GetAllAuthorsAsync(IReadOnlyList<string> repoPaths, CancellationToken ct = default)
        => Task.Run(() => GetAllAuthorsCore(repoPaths, ct), ct);

    /// <summary>Loads every commit across every repo, indexed by local-date. Filters re-aggregate from this in memory.</summary>
    public Task<Dictionary<DateOnly, List<GitCommitInfo>>> GetAllCommitsAsync(
        IReadOnlyList<string> repoPaths, CancellationToken ct = default)
        => Task.Run(() => GetAllCommitsCore(repoPaths, ct), ct);

    private static List<string> ScanForReposCore(string rootPath, CancellationToken ct)
    {
        var repos = new List<string>();
        foreach (var dir in Directory.EnumerateDirectories(rootPath))
        {
            ct.ThrowIfCancellationRequested();
            if (Repository.IsValid(dir))
                repos.Add(dir);
        }
        return repos;
    }

    private static List<string> GetAllAuthorsCore(IReadOnlyList<string> repoPaths, CancellationToken ct)
    {
        var authors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var repoPath in repoPaths)
        {
            ct.ThrowIfCancellationRequested();
            using var repo = new Repository(repoPath);
            foreach (var commit in QueryAllCommits(repo))
            {
                ct.ThrowIfCancellationRequested();
                authors.Add(commit.Author.Name);
            }
        }

        return authors.OrderBy(a => a, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static Dictionary<DateOnly, List<GitCommitInfo>> GetAllCommitsCore(
        IReadOnlyList<string> repoPaths, CancellationToken ct)
    {
        var byDay = new Dictionary<DateOnly, List<GitCommitInfo>>();

        foreach (var repoPath in repoPaths)
        {
            ct.ThrowIfCancellationRequested();
            var repoName = Path.GetFileName(repoPath);

            using var repo = new Repository(repoPath);
            var seen = new HashSet<string>();
            foreach (var commit in QueryAllCommits(repo))
            {
                ct.ThrowIfCancellationRequested();
                if (!seen.Add(commit.Sha))
                    continue;

                var date = DateOnly.FromDateTime(commit.Author.When.LocalDateTime);
                if (!byDay.TryGetValue(date, out var list))
                    byDay[date] = list = new List<GitCommitInfo>();

                list.Add(new GitCommitInfo
                {
                    RepoName = repoName,
                    Sha = commit.Sha[..7],
                    Message = commit.MessageShort,
                    Author = commit.Author.Name,
                    Date = commit.Author.When,
                });
            }
        }

        return byDay;
    }

    private static ICommitLog QueryAllCommits(Repository repo)
    {
        var filter = new CommitFilter
        {
            IncludeReachableFrom = repo.Branches,
            SortBy = CommitSortStrategies.Time
        };
        return repo.Commits.QueryBy(filter);
    }
}
