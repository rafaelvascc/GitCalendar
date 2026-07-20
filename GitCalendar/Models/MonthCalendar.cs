using System.Globalization;

namespace GitCalendar.Models;

public sealed class MonthCalendar
{
    public required int Year { get; init; }
    public required int Month { get; init; }
    public required string Name { get; init; }
    public required IReadOnlyList<DayActivity> Days { get; init; }

    public IReadOnlyList<string> WeekdayHeaders { get; } = LocalizedHeaders;

    private static readonly IReadOnlyList<string> LocalizedHeaders =
        CultureInfo.CurrentCulture.DateTimeFormat.ShortestDayNames
            .Select(d => d.ToUpper(CultureInfo.CurrentCulture))
            .ToList();
}
