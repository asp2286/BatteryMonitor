using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace BatteryMonitor.App;

internal static class TrayIconRenderer
{
    private const int Size = 32;

    /// <summary>Draws the level as a number on a colored square, or a dash when it is unknown.</summary>
    public static WindowIcon Render(int? percent, int threshold)
    {
        using var bitmap = new RenderTargetBitmap(new PixelSize(Size, Size));
        using (var context = bitmap.CreateDrawingContext())
        {
            context.DrawRectangle(BatteryColors.For(percent, threshold), null, new RoundedRect(new Rect(0, 0, Size, Size), 6));

            var text = new FormattedText(
                percent?.ToString(CultureInfo.InvariantCulture) ?? "–",
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default, weight: FontWeight.Bold),
                percent == 100 ? 17 : 22,
                Brushes.White);
            context.DrawText(text, new Point((Size - text.Width) / 2, (Size - text.Height) / 2));
        }

        return new WindowIcon(bitmap);
    }
}
