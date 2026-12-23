using Avalonia.Media;
using Avalonia.Media.Immutable;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

internal static class BatteryColors
{
    private static readonly IImmutableSolidColorBrush Unknown = new ImmutableSolidColorBrush(Color.Parse("#6B7280"));
    private static readonly IImmutableSolidColorBrush Low = new ImmutableSolidColorBrush(Color.Parse("#C62828"));
    private static readonly IImmutableSolidColorBrush Medium = new ImmutableSolidColorBrush(Color.Parse("#B45309"));
    private static readonly IImmutableSolidColorBrush Good = new ImmutableSolidColorBrush(Color.Parse("#2E7D32"));

    public static IImmutableSolidColorBrush For(int? percent) => percent switch
    {
        null => Unknown,
        < LowBatteryAlerts.LowBelow => Low,
        < 40 => Medium,
        _ => Good,
    };
}
