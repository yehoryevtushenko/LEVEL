using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LevelUp.Infrastructure;

namespace LevelUp.UI;

/// <summary>Bundled icons live inside the app assembly (icons.png resource). Sliced once in memory.</summary>
public static class BundledIconCache
{
    private static readonly Lazy<IReadOnlyDictionary<string, ImageSource>> Icons = new(Build);

    public static ImageSource? Get(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        return Icons.Value.TryGetValue(Path.GetFileName(fileName), out var icon) ? icon : null;
    }

    private static IReadOnlyDictionary<string, ImageSource> Build()
    {
        var sprite = LoadSprite();
        var result = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

        foreach (var (fileName, col, row) in IconSpriteService.AllSlots)
        {
            var icon = CropAndScale(sprite, col, row);
            if (icon is not null)
                result[fileName] = icon;
        }

        return result;
    }

    private static BitmapSource LoadSprite()
    {
        var uri = new Uri("pack://application:,,,/icons.png", UriKind.Absolute);
        var stream = System.Windows.Application.GetResourceStream(uri)?.Stream
            ?? throw new InvalidOperationException("icons.png is missing from application resources.");

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        BitmapSource frame = decoder.Frames[0];
        if (frame.Format != PixelFormats.Bgra32)
            frame = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        frame.Freeze();
        return frame;
    }

    private static ImageSource? CropAndScale(BitmapSource sprite, int col, int row)
    {
        var square = IconGridCropper.GetIconSquare(sprite.PixelWidth, sprite.PixelHeight, col, row);
        var srcSquare = new Int32Rect(square.X, square.Y, square.Width, square.Height);
        if (srcSquare.Width <= 0 || srcSquare.Height <= 0)
            return null;

        var cropped = new CroppedBitmap(sprite, srcSquare);
        var scale = IconGridCropper.OutputSize / (double)srcSquare.Width;
        var scaled = new TransformedBitmap(cropped, new ScaleTransform(scale, scale));
        scaled.Freeze();
        return scaled;
    }
}
