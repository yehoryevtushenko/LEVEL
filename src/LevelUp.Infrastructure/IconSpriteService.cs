using System.Drawing;
using LevelUp.Domain;

namespace LevelUp.Infrastructure;

/// <summary>Build-time sprite slicer + bundled icon catalog. No runtime file I/O for store builds.</summary>
public static class IconSpriteService
{
    public static IReadOnlyDictionary<string, string> CategoryToFileName { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Health"] = "health.png",
            ["Strength"] = "strength.png",
            ["Bike"] = "bike.png",
            ["Music"] = "music.png",
            ["Programming"] = "programming.png",
            ["Recovery"] = "recovery.png",
            ["Study"] = "study.png",
            ["German"] = "german.png",
            ["Ukrainian"] = "ukrainian.png",
            ["Gaming"] = "gaming.png"
        };

    private static readonly Dictionary<string, (int Col, int Row, string FileName)> Slots = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Health"] = (0, 0, "health.png"),
        ["Strength"] = (1, 0, "strength.png"),
        ["Bike"] = (2, 0, "bike.png"),
        ["Music"] = (3, 0, "music.png"),
        ["Programming"] = (4, 0, "programming.png"),
        ["Recovery"] = (0, 1, "recovery.png"),
        ["Study"] = (1, 1, "study.png"),
        ["German"] = (2, 1, "german.png"),
        ["Ukrainian"] = (3, 1, "ukrainian.png"),
        ["Gaming"] = (4, 1, "gaming.png")
    };

    public static IReadOnlyList<string> AllBundledFileNames { get; } =
        Slots.Values.Select(x => x.FileName).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();

    public static IReadOnlyList<(string FileName, int Col, int Row)> AllSlots { get; } =
        Slots.Values.Select(x => (x.FileName, x.Col, x.Row)).ToList();

    public static bool TryGetSlot(string fileName, out int col, out int row)
    {
        foreach (var slot in Slots.Values)
        {
            if (slot.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase))
            {
                col = slot.Col;
                row = slot.Row;
                return true;
            }
        }

        col = row = -1;
        return false;
    }

    /// <summary>Called only from the SliceIcons build tool.</summary>
    public static IReadOnlyList<string> SliceSprite(string spritePath, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);

        using var source = Image.FromFile(spritePath);
        var created = new List<string>();

        foreach (var slot in Slots.Values)
        {
            var destination = Path.Combine(outputDirectory, slot.FileName);
            CropCell(source, slot.Col, slot.Row, destination);
            created.Add(slot.FileName);
        }

        return created;
    }

    public static bool ApplyToCatalog(LevelUpData data)
    {
        var any = false;

        foreach (var (category, fileName) in CategoryToFileName)
        {
            data.CategoryIconPaths[category] = fileName;
            any = true;
        }

        foreach (var activity in data.ActivityCatalog)
        {
            if (CategoryToFileName.TryGetValue(activity.Category, out var fileName))
            {
                activity.IconImagePath = fileName;
                any = true;
            }
        }

        return any;
    }

    private static void CropCell(Image source, int col, int row, string destination)
    {
        var srcSquare = IconGridCropper.GetIconSquare(source.Width, source.Height, col, row);
        IconGridCropper.RenderSquare(source, srcSquare, destination);
    }
}
