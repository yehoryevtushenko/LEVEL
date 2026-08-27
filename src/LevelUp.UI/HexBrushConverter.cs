using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace LevelUp.UI;

public sealed class HexBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string hex || string.IsNullOrWhiteSpace(hex))
            return System.Windows.Media.Brushes.Transparent;

        try
        {
            return (System.Windows.Media.Brush)new BrushConverter().ConvertFrom(hex)!;
        }
        catch
        {
            return System.Windows.Media.Brushes.Transparent;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
