using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using GitCalendar.Models;
using GitCalendar.ViewModels;

namespace GitCalendar.Views;

public partial class MonthCalendarView : UserControl
{
    public MonthCalendarView()
    {
        InitializeComponent();
    }

    private void DayClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: DayActivity day }
            && !day.IsPadding
            && this.FindAncestorOfType<Window>() is { DataContext: MainWindowViewModel mwvm })
        {
            mwvm.YearCalendar.SelectDayCommand?.Execute(day.Date);
        }
    }
}
