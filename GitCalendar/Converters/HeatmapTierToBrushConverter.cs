using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace GitCalendar.Converters;

/// <summary>Maps a heatmap tier (-1 padding, 0..4) to a brush. Tier 0 = empty day, tier 4 = max activity.</summary>
public sealed class HeatmapTierToBrushConverter : IValueConverter
{
    public static readonly HeatmapTierToBrushConverter Instance = new();

    // GitHub-style 5-step ramp (dark theme greens). Padding (outside year) is transparent.
    private static readonly IBrush s_padding = Brushes.Transparent;
    private static readonly IBrush[] s_tiers =
    [
        new SolidColorBrush(Color.Parse("#1f242c")), // 0 — empty day, faintly visible against bg
        new SolidColorBrush(Color.Parse("#0e4429")), // 1
        new SolidColorBrush(Color.Parse("#006d32")), // 2
        new SolidColorBrush(Color.Parse("#26a641")), // 3
        new SolidColorBrush(Color.Parse("#39d353")), // 4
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
