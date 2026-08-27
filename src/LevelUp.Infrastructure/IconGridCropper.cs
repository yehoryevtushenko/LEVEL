using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace LevelUp.Infrastructure;

public static class IconGridCropper
{
    public const int Columns = 5;
    public const int Rows = 2;
    public const int OutputSize = 128;

    /// <summary>
    /// Each icon on the sprite is a square centered in its grid cell (e.g. 200×200 inside 200×250).
    /// </summary>
    public static Rectangle GetIconSquare(int imageWidth, int imageHeight, int col, int row)
    {
        var cellWidth = imageWidth / (double)Columns;
        var cellHeight = imageHeight / (double)Rows;
        var side = (int)Math.Round(Math.Min(cellWidth, cellHeight));
        var x = (int)Math.Round(col * cellWidth + (cellWidth - side) / 2.0);
        var y = (int)Math.Round(row * cellHeight + (cellHeight - side) / 2.0);
        return new Rectangle(x, y, side, side);
    }

    public static void RenderSquare(Image source, Rectangle srcSquare, string destination)
    {
        using var target = new Bitmap(OutputSize, OutputSize, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(target))
        {
            graphics.Clear(Color.Transparent);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.DrawImage(source, new Rectangle(0, 0, OutputSize, OutputSize), srcSquare, GraphicsUnit.Pixel);
        }

        target.Save(destination, ImageFormat.Png);
    }
}
