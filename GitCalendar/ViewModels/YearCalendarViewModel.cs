using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitCalendar.Models;

namespace GitCalendar.ViewModels;

public sealed record MonthOption(int Number, string Name);

public partial class YearCalendarViewModel : ObservableObject
{
    private IReadOnlyDictionary<DateOnly, int> _counts = new Dictionary<DateOnly, int>();
    private bool _suppressRebuild;

    [ObservableProperty]
    private int _year = DateTime.Today.Year;

    [ObservableProperty]
    private int _month = DateTime.Today.Month;

    public int SelectedMonthIndex
    {
        get => Month - 1;
        set { if (value is >= 0 and <= 11 && Month != value + 1) Month = value + 1; }
    }

    public int SelectedYearIndex
    {
        get
        {
            for (int i = 0; i < AvailableYears.Count; i++)
                if (AvailableYears[i] == Year) return i;
            return -1;
        }
        set
        {
            if (value >= 0 && value < AvailableYears.Count && Year != AvailableYears[value])
                Year = AvailableYears[value];
        }
    }

    [ObservableProperty]
    private MonthCalendar? _currentMonth;

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private string _selectedDateLabel = "";

    private DateOnly? _selectedDate;
    public DateOnly? SelectedDate
    {
        get => _selectedDate;
        set
        {
            if (_selectedDate == value) return;
            _selectedDate = value;
            OnPropertyChanged();
            UpdateSelectionFlags();
            SelectedDateLabel = value is { } d ? d.ToString("ddd, MMM d, yyyy", CultureInfo.CurrentCulture) : "";
        }
    }

    public ObservableCollection<int> AvailableYears { get; } = [];
    public ObservableCollection<MonthOption> MonthOptions { get; } = [];

    public IRelayCommand<DateOnly>? SelectDayCommand { get; set; }

    public YearCalendarViewModel()
    {
        var fmt = CultureInfo.CurrentCulture.DateTimeFormat;
        for (int i = 1; i <= 12; i++)
            MonthOptions.Add(new MonthOption(i, Capitalize(fmt.GetMonthName(i))));

        EnsureYearAvailable(Year);
        RebuildCurrentMonth();
    }

    public void SetCounts(IReadOnlyDictionary<DateOnly, int> counts)
    {
        _counts = counts;

        AvailableYears.Clear();
        var years = counts.Keys.Select(d => d.Year).Concat([DateTime.Today.Year]).Distinct().OrderByDescending(y => y);
        foreach (var y in years) AvailableYears.Add(y);
        OnPropertyChanged(nameof(SelectedYearIndex));
        HasData = counts.Count > 0;

        var targetYear = HasData
            ? (_selectedDate is { } sd && AvailableYears.Contains(sd.Year) ? sd.Year : AvailableYears.FirstOrDefault(DateTime.Today.Year))
            : DateTime.Today.Year;
        var targetMonth = HasData && _selectedDate is { } sd2 && sd2.Year == targetYear ? sd2.Month : Month;

        _suppressRebuild = true;
        try
        {
            Year = targetYear;
            Month = targetMonth;
            EnsureYearAvailable(Year);
        }
        finally { _suppressRebuild = false; }

        RebuildCurrentMonth();
    }

    partial void OnYearChanged(int value)
    {
        EnsureYearAvailable(value);
        OnPropertyChanged(nameof(SelectedYearIndex));
        if (!_suppressRebuild) RebuildCurrentMonth();
    }

    partial void OnMonthChanged(int value)
    {
        OnPropertyChanged(nameof(SelectedMonthIndex));
        if (!_suppressRebuild) RebuildCurrentMonth();
    }

    [RelayCommand]
    private void PreviousMonth()
    {
        _suppressRebuild = true;
        try
        {
            if (Month == 1) { Year--; Month = 12; EnsureYearAvailable(Year); }
            else Month--;
        }
        finally { _suppressRebuild = false; }
        RebuildCurrentMonth();
    }

    [RelayCommand]
    private void NextMonth()
    {
        _suppressRebuild = true;
        try
        {
            if (Month == 12) { Year++; Month = 1; EnsureYearAvailable(Year); }
            else Month++;
        }
        finally { _suppressRebuild = false; }
        RebuildCurrentMonth();
    }

    private void EnsureYearAvailable(int y)
    {
        if (AvailableYears.Contains(y)) return;
        var idx = 0;
        while (idx < AvailableYears.Count && AvailableYears[idx] > y) idx++;
        AvailableYears.Insert(idx, y);
        OnPropertyChanged(nameof(SelectedYearIndex));
    }

    private void RebuildCurrentMonth()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var firstOfMonth = new DateOnly(Year, Month, 1);
        var gridStart = firstOfMonth.AddDays(-(int)firstOfMonth.DayOfWeek);

        var days = new List<DayActivity>(42);
        for (int i = 0; i < 42; i++)
        {
            var date = gridStart.AddDays(i);
            var inMonth = date.Year == Year && date.Month == Month;
            var count = inMonth ? _counts.GetValueOrDefault(date) : 0;
            var tier = inMonth ? ComputeTier(count) : -1;
            days.Add(new DayActivity
            {
                Date = date,
                Count = count,
                Tier = tier,
                IsToday = inMonth && date == today,
                IsInMonth = inMonth,
                IsSelected = _selectedDate.HasValue && inMonth && date == _selectedDate.Value,
            });
        }

        CurrentMonth = new MonthCalendar
        {
            Year = Year,
            Month = Month,
            Name = Capitalize(firstOfMonth.ToString("MMMM yyyy", CultureInfo.CurrentCulture)),
            Days = days,
        };
    }

    private void UpdateSelectionFlags()
    {
        if (CurrentMonth is null) return;
        var sel = _selectedDate;
        foreach (var c in CurrentMonth.Days)
            c.IsSelected = sel.HasValue && c.IsInMonth && c.Date == sel.Value;
    }

    private static int ComputeTier(int count) => count switch
    {
        0 => 0,
        1 => 1,
        >= 2 and <= 3 => 2,
        >= 4 and <= 7 => 3,
        _ => 4,
    };

    private static string Capitalize(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0], CultureInfo.CurrentCulture) + s[1..];
}
