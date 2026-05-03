using System.IO;
using GitCalendar.Models;
using LibGit2Sharp;

namespace GitCalendar.Services;

public class GitScannerService
{
    public List<string> ScanForRepos(string rootPath)
    {
        var repos = new List<string>();

        foreach (var dir in Directory.GetDirectories(rootPath))
        {
            if (Repository.IsValid(dir))
                repos.Add(dir);
        }

        return repos;
    }

    public Dictionary<string, List<GitCommitInfo>> GetCommitsForDate(List<string> repoPaths, DateOnly date)
    {
        var result = new Dictionary<string, List<GitCommitInfo>>();

        foreach (var repoPath in repoPaths)
        {
            var repoName = Path.GetFileName(repoPath);
            var commits = new List<GitCommitInfo>();

            using var repo = new Repository(repoPath);
            var seen = new HashSet<string>();
            foreach (var commit in QueryAllCommits(repo))
            {
                if (!seen.Add(commit.Sha))
                    continue;

                var commitDate = DateOnly.FromDateTime(commit.Author.When.LocalDateTime);
                if (commitDate == date)
                {
                    commits.Add(new GitCommitInfo
                    {
                        RepoName = repoName,
                        Sha = commit.Sha[..7],
                        Message = commit.MessageShort,
                        Author = commit.Author.Name,
                        Date = commit.Author.When
                    });
                }
            }

            if (commits.Count > 0)
                result[repoName] = commits;
        }

        return result;
    }

    public List<string> GetAllAuthors(List<string> repoPaths)
    {
        var authors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var repoPath in repoPaths)
        {
            using var repo = new Repository(repoPath);
            foreach (var commit in QueryAllCommits(repo))
            {
                authors.Add(commit.Author.Name);
            }
        }

        return authors.OrderBy(a => a, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public HashSet<DateOnly> GetAllCommitDates(List<string> repoPaths)
    {
        var dates = new HashSet<DateOnly>();

        foreach (var repoPath in repoPaths)
        {
            using var repo = new Repository(repoPath);
            foreach (var commit in QueryAllCommits(repo))
            {
                dates.Add(DateOnly.FromDateTime(commit.Author.When.LocalDateTime));
            }
        }

        return dates;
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
