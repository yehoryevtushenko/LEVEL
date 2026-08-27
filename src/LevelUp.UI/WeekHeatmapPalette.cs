using System.Windows.Media;

namespace LevelUp.UI;

internal static class WeekHeatmapPalette
{
    private static readonly SolidColorBrush Future = Create(0x3A, 0x3A, 0x3A);

    public static System.Windows.Media.Brush FutureWeek => Future;

    public static System.Windows.Media.Brush ForCompletion(int percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        return new SolidColorBrush(Interpolate(percent));
    }

    private static System.Windows.Media.Color Interpolate(int percent)
    {
        const byte redR = 0x8B, redG = 0x00, redB = 0x00;
        const byte yellowR = 0xFF, yellowG = 0xD7, yellowB = 0x00;
        const byte greenR = 0x00, greenG = 0x64, greenB = 0x00;

        if (percent <= 50)
        {
            var t = percent / 50d;
            return System.Windows.Media.Color.FromRgb(
                Lerp(redR, yellowR, t),
                Lerp(redG, yellowG, t),
                Lerp(redB, yellowB, t));
        }

        var u = (percent - 50) / 50d;
        return System.Windows.Media.Color.FromRgb(
            Lerp(yellowR, greenR, u),
            Lerp(yellowG, greenG, u),
            Lerp(yellowB, greenB, u));
    }

    private static byte Lerp(byte from, byte to, double t) =>
        (byte)Math.Round(from + (to - from) * t);

    private static SolidColorBrush Create(byte r, byte g, byte b) =>
        new(System.Windows.Media.Color.FromRgb(r, g, b));
}
