using System.IO;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitCalendar.Models;
using GitCalendar.Services;

namespace GitCalendar.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly GitScannerService _scanner = new();
    private List<string> _repoPaths = [];
    private Dictionary<DateOnly, List<GitCommitInfo>> _allCommitsByDay = [];

    public SidebarViewModel Sidebar { get; } = new();
    public YearCalendarViewModel YearCalendar { get; } = new();
    public DayDetailViewModel DayDetail { get; } = new();

    [ObservableProperty]
    private string _statusText = "Pick a folder and scan to begin.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    private bool _isScanning;

    [ObservableProperty]
    private bool _isDarkMode = true;

    public MainWindowViewModel()
    {
        YearCalendar.SelectDayCommand = SelectDayCommand;
        Sidebar.FiltersChanged += (_, _) => RecomputeFilters();
    }

    partial void OnIsDarkModeChanged(bool value)
    {
        if (Application.Current is { } app)
            app.RequestedThemeVariant = value ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    [RelayCommand]
    private void ToggleTheme() => IsDarkMode = !IsDarkMode;

    [RelayCommand]
    private void SelectDay(DateOnly date)
    {
        DayDetail.Date = date;
        YearCalendar.SelectedDate = date;
        RefreshDayDetail();
    }

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task ScanAsync()
    {
        var rootPath = (Sidebar.FolderPath ?? "").Trim();
        if (rootPath.Length == 0 || !Directory.Exists(rootPath))
        {
            StatusText = "Please select a valid folder.";
            return;
        }

        IsScanning = true;
        StatusText = "Scanning for repositories…";

        try
        {
            _repoPaths = await _scanner.ScanForReposAsync(rootPath);
            if (_repoPaths.Count == 0)
            {
                StatusText = "No git repositories found in immediate subfolders.";
                _allCommitsByDay = [];
                Sidebar.ResetWith([], []);
                YearCalendar.SetCounts(new Dictionary<DateOnly, int>());
                DayDetail.ShowEmpty("No repositories found");
                return;
            }

            StatusText = $"Found {_repoPaths.Count} repo(s). Loading authors…";
            var authors = await _scanner.GetAllAuthorsAsync(_repoPaths);
            var repoNames = _repoPaths
                .Select(Path.GetFileName)
                .Where(n => !string.IsNullOrEmpty(n))
                .Cast<string>()
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
            Sidebar.ResetWith(repoNames, authors);

            StatusText = $"Found {_repoPaths.Count} repo(s) · {authors.Count} author(s). Loading commits…";

            _allCommitsByDay = await _scanner.GetAllCommitsAsync(_repoPaths);

            // ResetWith already raised FiltersChanged once which triggered a recompute — but at that
            // point _allCommitsByDay was still empty. Recompute again now that data is loaded.
            RecomputeFilters();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
        }
    }

    private bool CanScan() => !IsScanning;

    private void RecomputeFilters()
    {
        var repoSet = Sidebar.Repos.Where(r => r.IsSelected).Select(r => r.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var authorSet = Sidebar.Authors.Where(a => a.IsSelected).Select(a => a.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var messageFilter = (Sidebar.MessageFilter ?? "").Trim();

        bool Passes(GitCommitInfo c) =>
            (repoSet.Count == 0 || repoSet.Contains(c.RepoName)) &&
            (authorSet.Count == 0 || authorSet.Contains(c.Author)) &&
            (messageFilter.Length == 0 || c.Message.Contains(messageFilter, StringComparison.OrdinalIgnoreCase));

        var filteredCounts = new Dictionary<DateOnly, int>(_allCommitsByDay.Count);
        var totalFilteredCommits = 0;
        foreach (var (date, commits) in _allCommitsByDay)
        {
            var n = 0;
            foreach (var c in commits) if (Passes(c)) n++;
            if (n > 0)
            {
                filteredCounts[date] = n;
                totalFilteredCommits += n;
            }
        }

        YearCalendar.SetCounts(filteredCounts);
        RefreshDayDetail();

        StatusText = _repoPaths.Count == 0
            ? "Pick a folder and scan to begin."
            : $"{_repoPaths.Count} repo(s) · {Sidebar.Authors.Count} author(s) · {totalFilteredCommits:N0} commits match";
    }

    private void RefreshDayDetail()
    {
        if (DayDetail.Date is not { } date)
        {
            DayDetail.ShowEmpty();
            return;
        }

        if (!_allCommitsByDay.TryGetValue(date, out var commits))
        {
            DayDetail.ShowEmpty();
            return;
        }

        var repoSet = Sidebar.Repos.Where(r => r.IsSelected).Select(r => r.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var authorSet = Sidebar.Authors.Where(a => a.IsSelected).Select(a => a.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var messageFilter = (Sidebar.MessageFilter ?? "").Trim();

        bool Passes(GitCommitInfo c) =>
            (repoSet.Count == 0 || repoSet.Contains(c.RepoName)) &&
            (authorSet.Count == 0 || authorSet.Contains(c.Author)) &&
            (messageFilter.Length == 0 || c.Message.Contains(messageFilter, StringComparison.OrdinalIgnoreCase));

        var groups = commits
            .Where(Passes)
            .GroupBy(c => c.RepoName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => new RepoCommitGroup(g.Key, g.OrderByDescending(c => c.Date).ToList()));

        DayDetail.Show(date, groups);
    }
}
