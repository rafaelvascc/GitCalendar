namespace GitCalendar.Models;

public class GitCommitInfo
{
    public required string RepoName { get; init; }
    public required string Sha { get; init; }
    public required string Message { get; init; }
    public required string Author { get; init; }
    public required DateTimeOffset Date { get; init; }
}
