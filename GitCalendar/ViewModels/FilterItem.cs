using CommunityToolkit.Mvvm.ComponentModel;

namespace GitCalendar.ViewModels;

public partial class FilterItem : ObservableObject
{
    public required string Name { get; init; }

    [ObservableProperty]
    private bool _isSelected = true;

    [ObservableProperty]
    private bool _isVisible = true;
}
