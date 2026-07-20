using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GitCalendar.ViewModels;

public partial class SidebarViewModel : ObservableObject
{
    private bool _isBulkUpdating;

    public event EventHandler? FiltersChanged;

    [ObservableProperty]
    private string _folderPath = "";

    [ObservableProperty]
    private string _repoSearch = "";

    [ObservableProperty]
    private string _authorSearch = "";

    [ObservableProperty]
    private string _messageFilter = "";

    [ObservableProperty]
    private bool _allReposSelected = true;

    [ObservableProperty]
    private bool _allAuthorsSelected = true;

    public ObservableCollection<FilterItem> Repos { get; } = [];
    public ObservableCollection<FilterItem> Authors { get; } = [];

    public void ResetWith(IEnumerable<string> repoNames, IEnumerable<string> authorNames)
    {
        _isBulkUpdating = true;
        try
        {
            foreach (var r in Repos) r.PropertyChanged -= OnFilterItemChanged;
            foreach (var a in Authors) a.PropertyChanged -= OnFilterItemChanged;

            Repos.Clear();
            foreach (var name in repoNames)
            {
                var item = new FilterItem { Name = name };
                item.PropertyChanged += OnFilterItemChanged;
                Repos.Add(item);
            }

            Authors.Clear();
            foreach (var name in authorNames)
            {
                var item = new FilterItem { Name = name };
                item.PropertyChanged += OnFilterItemChanged;
                Authors.Add(item);
            }

            AllReposSelected = true;
            AllAuthorsSelected = true;
            ApplyRepoVisibility();
            ApplyAuthorVisibility();
        }
        finally
        {
            _isBulkUpdating = false;
        }
        // Caller (MainWindowViewModel) is responsible for triggering a filter recompute once it
        // has loaded commit data — we don't raise FiltersChanged here to avoid a flash of "0 commits".
    }

    partial void OnAllReposSelectedChanged(bool value)
    {
        if (_isBulkUpdating) return;
        _isBulkUpdating = true;
        try
        {
            foreach (var r in Repos)
                if (r.IsVisible) r.IsSelected = value;
        }
        finally { _isBulkUpdating = false; }
        FiltersChanged?.Invoke(this, EventArgs.Empty);
    }

    partial void OnAllAuthorsSelectedChanged(bool value)
    {
        if (_isBulkUpdating) return;
        _isBulkUpdating = true;
        try
        {
            foreach (var a in Authors)
                if (a.IsVisible) a.IsSelected = value;
        }
        finally { _isBulkUpdating = false; }
        FiltersChanged?.Invoke(this, EventArgs.Empty);
    }

    partial void OnRepoSearchChanged(string value) => ApplyRepoVisibility();
    partial void OnAuthorSearchChanged(string value) => ApplyAuthorVisibility();
    partial void OnMessageFilterChanged(string value) => FiltersChanged?.Invoke(this, EventArgs.Empty);

    private void OnFilterItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_isBulkUpdating) return;
        if (e.PropertyName == nameof(FilterItem.IsSelected))
            FiltersChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyRepoVisibility()
    {
        var filter = (RepoSearch ?? "").Trim();
        foreach (var r in Repos)
            r.IsVisible = filter.Length == 0 || r.Name.Contains(filter, StringComparison.OrdinalIgnoreCase);
    }

    private void ApplyAuthorVisibility()
    {
        var filter = (AuthorSearch ?? "").Trim();
        foreach (var a in Authors)
            a.IsVisible = filter.Length == 0 || a.Name.Contains(filter, StringComparison.OrdinalIgnoreCase);
    }
}
