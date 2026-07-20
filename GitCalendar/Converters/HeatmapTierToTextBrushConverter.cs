using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace GitCalendar.Converters;

/// <summary>Day-number color tuned for legibility against each tier's background.</summary>
public sealed class HeatmapTierToTextBrushConverter : IValueConverter
{
    public static readonly HeatmapTierToTextBrushConverter Instance = new();

    private static readonly IBrush s_padding = new SolidColorBrush(Color.Parse("#5a6066"));
    private static readonly IBrush[] s_tiers =
    [
        new SolidColorBrush(Color.Parse("#9aa3b1")), // 0 — muted on the near-black background
        new SolidColorBrush(Color.Parse("#e6edf3")), // 1 — light on dark green
        new SolidColorBrush(Color.Parse("#ffffff")), // 2
        new SolidColorBrush(Color.Parse("#ffffff")), // 3
        new SolidColorBrush(Color.Parse("#0d1117")), // 4 — dark on bright green for contrast
    ];

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int tier) return s_tiers[0];
        if (tier < 0) return s_padding;
        if (tier > 4) tier = 4;
        return s_tiers[tier];
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
