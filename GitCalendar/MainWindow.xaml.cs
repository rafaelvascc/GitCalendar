using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using GitCalendar.Models;
using GitCalendar.Services;
using Microsoft.Win32;

namespace GitCalendar;

public partial class MainWindow : Window
{
    private readonly GitScannerService _scanner = new();
    private List<string> _repoPaths = [];
    private HashSet<DateOnly> _commitDates = [];
    private Dictionary<string, List<GitCommitInfo>> _currentDayCommits = [];
    private HashSet<string> _selectedAuthors = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _selectedRepos = new(StringComparer.OrdinalIgnoreCase);

    public MainWindow()
    {
        InitializeComponent();
        CommitCalendar.SelectedDate = DateTime.Today;
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select folder containing git repositories"
        };

        if (dialog.ShowDialog() == true)
        {
            FolderPathTextBox.Text = dialog.FolderName;
        }
    }

    private async void ScanButton_Click(object sender, RoutedEventArgs e)
    {
        var rootPath = FolderPathTextBox.Text.Trim();
        if (string.IsNullOrEmpty(rootPath) || !Directory.Exists(rootPath))
        {
            StatusText.Text = "Please select a valid folder.";
            return;
        }

        ScanButton.IsEnabled = false;
        StatusText.Text = "Scanning for repositories...";

        try
        {
            _repoPaths = await Task.Run(() => _scanner.ScanForRepos(rootPath));

            if (_repoPaths.Count == 0)
            {
                StatusText.Text = "No git repositories found in immediate subfolders.";
                _commitDates = [];
                CommitListControl.ItemsSource = null;
                return;
            }

            StatusText.Text = $"Found {_repoPaths.Count} repo(s). Loading commit dates...";

            _commitDates = await Task.Run(() => _scanner.GetAllCommitDates(_repoPaths));

            // Populate author filter
            var authors = await Task.Run(() => _scanner.GetAllAuthors(_repoPaths));
            PopulateAuthorCheckBoxes(authors);

            // Populate repository filter — repo names are derived from the scanned paths.
            var repoNames = _repoPaths
                .Select(Path.GetFileName)
                .Where(n => !string.IsNullOrEmpty(n))
                .Cast<string>()
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
            PopulateRepoCheckBoxes(repoNames);

            StatusText.Text = $"Found {_repoPaths.Count} repo(s) · {_commitDates.Count} day(s) with commits";

            // Refresh current selection
            if (CommitCalendar.SelectedDate.HasValue)
                LoadCommitsForDate(DateOnly.FromDateTime(CommitCalendar.SelectedDate.Value));
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Error: {ex.Message}";
        }
        finally
        {
            ScanButton.IsEnabled = true;
        }
    }

    private void CommitCalendar_SelectedDatesChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (CommitCalendar.SelectedDate.HasValue)
        {
            var date = DateOnly.FromDateTime(CommitCalendar.SelectedDate.Value);
            LoadCommitsForDate(date);
        }
    }

    private async void LoadCommitsForDate(DateOnly date)
    {
        if (_repoPaths.Count == 0)
        {
            SelectedDateHeader.Text = $"{date:MMMM d, yyyy} — scan a folder first";
            CommitListControl.ItemsSource = null;
            return;
        }

        SelectedDateHeader.Text = $"{date:MMMM d, yyyy}";

        _currentDayCommits = await Task.Run(() => _scanner.GetCommitsForDate(_repoPaths, date));
        ApplyFilters();
    }

    private void MessageFilterTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilters();
    }

    private void AuthorSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyAuthorVisibilityFilter();
    }

    private void ApplyAuthorVisibilityFilter()
    {
        var filter = AuthorSearchTextBox?.Text?.Trim() ?? "";
        foreach (var cb in AuthorCheckBoxPanel.Children.OfType<CheckBox>())
        {
            if (cb.Tag is not string tag || tag == "__all__")
                continue;
            cb.Visibility = tag.Contains(filter, StringComparison.OrdinalIgnoreCase)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    private void PopulateAuthorCheckBoxes(List<string> authors)
    {
        AuthorCheckBoxPanel.Children.Clear();
        _selectedAuthors.Clear();

        // Add "All" checkbox
        var allCb = new CheckBox
        {
            Content = "All authors",
            Tag = "__all__",
            IsChecked = true,
            Margin = new Thickness(4, 3, 4, 3)
        };
        allCb.Checked += AllAuthorCheckBox_Changed;
        allCb.Unchecked += AllAuthorCheckBox_Changed;
        AuthorCheckBoxPanel.Children.Add(allCb);

        foreach (var author in authors)
        {
            _selectedAuthors.Add(author);
            var cb = new CheckBox
            {
                Content = author,
                Tag = author,
                IsChecked = true,
                Margin = new Thickness(4, 3, 4, 3)
            };
            cb.Checked += AuthorCheckBox_Changed;
            cb.Unchecked += AuthorCheckBox_Changed;
            AuthorCheckBoxPanel.Children.Add(cb);
        }

        ApplyAuthorVisibilityFilter();
        UpdateAuthorDropdownLabel();
    }

    private void AllAuthorCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        var allCb = (CheckBox)sender;
        var isChecked = allCb.IsChecked == true;

        // Set all individual checkboxes to match — the search filter only hides rows, it never changes
        // which authors are selected, so "All authors" must act on every author (visible and hidden alike).
        foreach (var child in AuthorCheckBoxPanel.Children.OfType<CheckBox>())
        {
            if (child.Tag is string tag && tag != "__all__")
            {
                child.IsChecked = isChecked;
            }
        }
    }

    private void AuthorCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        var cb = (CheckBox)sender;
        var author = cb.Tag as string ?? "";
        if (author == "__all__") return;

        if (cb.IsChecked == true)
            _selectedAuthors.Add(author);
        else
            _selectedAuthors.Remove(author);

        // Update the "All" checkbox state
        var allCb = AuthorCheckBoxPanel.Children.OfType<CheckBox>()
            .FirstOrDefault(c => c.Tag is string t && t == "__all__");
        if (allCb != null)
        {
            var individualBoxes = AuthorCheckBoxPanel.Children.OfType<CheckBox>()
                .Where(c => c.Tag is string t && t != "__all__").ToList();
            var allChecked = individualBoxes.All(c => c.IsChecked == true);

            allCb.Checked -= AllAuthorCheckBox_Changed;
            allCb.Unchecked -= AllAuthorCheckBox_Changed;
            allCb.IsChecked = allChecked;
            allCb.Checked += AllAuthorCheckBox_Changed;
            allCb.Unchecked += AllAuthorCheckBox_Changed;
        }

        UpdateAuthorDropdownLabel();
        ApplyFilters();
    }

    private void AuthorDropdownToggle_Click(object sender, RoutedEventArgs e)
    {
        AuthorPopup.IsOpen = !AuthorPopup.IsOpen;
        if (AuthorPopup.IsOpen)
        {
            // Defer focus until after the popup is rendered; immediate Focus() can be eaten by the fade animation.
            Dispatcher.BeginInvoke(() => AuthorSearchTextBox.Focus(), DispatcherPriority.Input);
        }
    }

    private void AuthorPopup_Closed(object? sender, EventArgs e)
    {
        AuthorDropdownToggle.IsChecked = false;
        UpdateAuthorDropdownLabel();
        ApplyFilters();
    }

    private void UpdateAuthorDropdownLabel()
    {
        var totalAuthors = AuthorCheckBoxPanel.Children.OfType<CheckBox>()
            .Count(c => c.Tag is string t && t != "__all__");
        var selectedCount = _selectedAuthors.Count;

        // Find the label inside the ToggleButton template
        var label = FindAuthorDropdownLabel();
        if (label == null) return;

        if (selectedCount == 0)
            label.Text = "No authors";
        else if (selectedCount == totalAuthors)
            label.Text = "All authors";
        else if (selectedCount == 1)
            label.Text = _selectedAuthors.First();
        else
            label.Text = $"{selectedCount} authors";
    }

    private TextBlock? FindAuthorDropdownLabel()
    {
        // Walk the visual tree of the ToggleButton to find the label
        return FindChild<TextBlock>(AuthorDropdownToggle, "AuthorDropdownLabel");
    }

    private void PopulateRepoCheckBoxes(List<string> repoNames)
    {
        RepoCheckBoxPanel.Children.Clear();
        _selectedRepos.Clear();

        var allCb = new CheckBox
        {
            Content = "All repositories",
            Tag = "__all__",
            IsChecked = true,
            Margin = new Thickness(4, 3, 4, 3)
        };
        allCb.Checked += AllRepoCheckBox_Changed;
        allCb.Unchecked += AllRepoCheckBox_Changed;
        RepoCheckBoxPanel.Children.Add(allCb);

        foreach (var name in repoNames)
        {
            _selectedRepos.Add(name);
            var cb = new CheckBox
            {
                Content = name,
                Tag = name,
                IsChecked = true,
                Margin = new Thickness(4, 3, 4, 3)
            };
            cb.Checked += RepoCheckBox_Changed;
            cb.Unchecked += RepoCheckBox_Changed;
            RepoCheckBoxPanel.Children.Add(cb);
        }

        ApplyRepoVisibilityFilter();
        UpdateRepoDropdownLabel();
    }

    private void AllRepoCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        var allCb = (CheckBox)sender;
        var isChecked = allCb.IsChecked == true;

        foreach (var child in RepoCheckBoxPanel.Children.OfType<CheckBox>())
        {
            if (child.Tag is string tag && tag != "__all__")
            {
                child.IsChecked = isChecked;
            }
        }
    }

    private void RepoCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        var cb = (CheckBox)sender;
        var repoName = cb.Tag as string ?? "";
        if (repoName == "__all__") return;

        if (cb.IsChecked == true)
            _selectedRepos.Add(repoName);
        else
            _selectedRepos.Remove(repoName);

        var allCb = RepoCheckBoxPanel.Children.OfType<CheckBox>()
            .FirstOrDefault(c => c.Tag is string t && t == "__all__");
        if (allCb != null)
        {
            var individualBoxes = RepoCheckBoxPanel.Children.OfType<CheckBox>()
                .Where(c => c.Tag is string t && t != "__all__").ToList();
            var allChecked = individualBoxes.All(c => c.IsChecked == true);

            allCb.Checked -= AllRepoCheckBox_Changed;
            allCb.Unchecked -= AllRepoCheckBox_Changed;
            allCb.IsChecked = allChecked;
            allCb.Checked += AllRepoCheckBox_Changed;
            allCb.Unchecked += AllRepoCheckBox_Changed;
        }

        UpdateRepoDropdownLabel();
        ApplyFilters();
    }

    private void RepoSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyRepoVisibilityFilter();
    }

    private void ApplyRepoVisibilityFilter()
    {
        var filter = RepoSearchTextBox?.Text?.Trim() ?? "";
        foreach (var cb in RepoCheckBoxPanel.Children.OfType<CheckBox>())
        {
            if (cb.Tag is not string tag || tag == "__all__")
                continue;
            cb.Visibility = tag.Contains(filter, StringComparison.OrdinalIgnoreCase)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    private void RepoDropdownToggle_Click(object sender, RoutedEventArgs e)
    {
        RepoPopup.IsOpen = !RepoPopup.IsOpen;
        if (RepoPopup.IsOpen)
        {
            Dispatcher.BeginInvoke(() => RepoSearchTextBox.Focus(), DispatcherPriority.Input);
        }
    }

    private void RepoPopup_Closed(object? sender, EventArgs e)
    {
        RepoDropdownToggle.IsChecked = false;
        UpdateRepoDropdownLabel();
        ApplyFilters();
    }

    private void UpdateRepoDropdownLabel()
    {
        var totalRepos = RepoCheckBoxPanel.Children.OfType<CheckBox>()
            .Count(c => c.Tag is string t && t != "__all__");
        var selectedCount = _selectedRepos.Count;

        var label = FindChild<TextBlock>(RepoDropdownToggle, "RepoDropdownLabel");
        if (label == null) return;

        if (selectedCount == 0)
            label.Text = "No repositories";
        else if (selectedCount == totalRepos)
            label.Text = "All repositories";
        else if (selectedCount == 1)
            label.Text = _selectedRepos.First();
        else
            label.Text = $"{selectedCount} repositories";
    }

    private static T? FindChild<T>(DependencyObject parent, string name) where T : FrameworkElement
    {
        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T t && t.Name == name)
                return t;
            var result = FindChild<T>(child, name);
            if (result != null)
                return result;
        }
        return null;
    }

    private void ApplyFilters()
    {
        if (_currentDayCommits.Count == 0 && _repoPaths.Count == 0)
        {
            CommitListControl.ItemsSource = null;
            return;
        }

        var messageFilter = MessageFilterTextBox?.Text?.Trim() ?? "";

        var viewItems = new List<RepoCommitGroup>();

        foreach (var (repoName, commits) in _currentDayCommits)
        {
            if (_selectedRepos.Count > 0 && !_selectedRepos.Contains(repoName))
                continue;

            var filtered = commits.Where(c =>
            {
                if (_selectedAuthors.Count > 0 && !_selectedAuthors.Contains(c.Author))
                    return false;
                if (messageFilter.Length > 0 && !c.Message.Contains(messageFilter, StringComparison.OrdinalIgnoreCase))
                    return false;
                return true;
            }).ToList();

            if (filtered.Count > 0)
                viewItems.Add(new RepoCommitGroup { RepoName = repoName, Commits = filtered });
        }

        CommitListControl.ItemsSource = viewItems;

        var totalCommits = viewItems.Sum(g => g.Commits.Count);
        var dateStr = CommitCalendar.SelectedDate.HasValue
            ? DateOnly.FromDateTime(CommitCalendar.SelectedDate.Value).ToString("yyyy-MM-dd")
            : "—";
        StatusText.Text = $"Found {_repoPaths.Count} repo(s) · {totalCommits} commit(s) on {dateStr}";
    }
}

public class RepoCommitGroup
{
    public required string RepoName { get; set; }
    public required List<GitCommitInfo> Commits { get; set; }
}
