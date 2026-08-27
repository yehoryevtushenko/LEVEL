using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LevelUp.Infrastructure;

namespace LevelUp.UI;

public static class IconImageHelper
{
    public static ImageSource? Load(string? fileName, int size = 64)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        var name = Path.GetFileName(fileName);

        if (ActivityIconService.IsBundledIcon(name))
            return Scale(BundledIconCache.Get(name), size);

        var userPath = ActivityIconService.ResolveUserIconPath(name);
        return userPath is null ? null : LoadFromDisk(userPath, size);
    }

    private static ImageSource? Scale(ImageSource? source, int size)
    {
        if (source is not BitmapSource bitmap)
            return source;

        if (bitmap.PixelWidth == size && bitmap.PixelHeight == size)
            return bitmap;

        var scale = size / (double)bitmap.PixelWidth;
        var scaled = new TransformedBitmap(bitmap, new ScaleTransform(scale, scale));
        scaled.Freeze();
        return scaled;
    }

    private static ImageSource? LoadFromDisk(string fullPath, int size)
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(fullPath, UriKind.Absolute);
            image.DecodePixelWidth = size;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }
}
