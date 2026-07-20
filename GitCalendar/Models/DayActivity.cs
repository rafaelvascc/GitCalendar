using CommunityToolkit.Mvvm.ComponentModel;

namespace GitCalendar.Models;

/// <summary>One cell in a month grid. Tier is GitHub-style 0..4 saturation; padding cells (from adjacent months) have Tier=-1.</summary>
public partial class DayActivity : ObservableObject
{
    public required DateOnly Date { get; init; }
    public required int Count { get; init; }
    public required int Tier { get; init; }
    public required bool IsToday { get; init; }
    public required bool IsInMonth { get; init; }

    [ObservableProperty]
    private bool _isSelected;

    public bool IsPadding => !IsInMonth;
    public int Day => Date.Day;
}
