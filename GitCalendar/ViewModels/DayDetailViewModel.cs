using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using GitCalendar.Models;

namespace GitCalendar.ViewModels;

public sealed record RepoCommitGroup(string RepoName, IReadOnlyList<GitCommitInfo> Commits);

public partial class DayDetailViewModel : ObservableObject
{
    [ObservableProperty]
    private DateOnly? _date;

    [ObservableProperty]
    private int _totalCommits;

    [ObservableProperty]
    private int _totalRepos;

    [ObservableProperty]
    private string _headerText = "Pick a day in the heatmap";

    [ObservableProperty]
    private bool _hasContent;

    public ObservableCollection<RepoCommitGroup> Groups { get; } = [];

    public void ShowEmpty(string message = "No commits on this day")
    {
        Groups.Clear();
        TotalCommits = 0;
        TotalRepos = 0;
        HasContent = false;
        HeaderText = Date is { } d ? $"{d:MMMM d, yyyy}" : message;
    }

    public void Show(DateOnly date, IEnumerable<RepoCommitGroup> groups)
    {
        Date = date;
        Groups.Clear();
        foreach (var g in groups) Groups.Add(g);
        TotalRepos = Groups.Count;
        TotalCommits = Groups.Sum(g => g.Commits.Count);
        HasContent = TotalCommits > 0;
        HeaderText = HasContent
            ? $"{date:MMMM d, yyyy} — {TotalCommits:N0} commit(s) across {TotalRepos} repo(s)"
            : $"{date:MMMM d, yyyy} — no commits match the current filters";
    }
}
