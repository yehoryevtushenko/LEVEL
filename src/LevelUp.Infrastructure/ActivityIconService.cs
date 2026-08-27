namespace LevelUp.Infrastructure;

public static class ActivityIconService
{
    /// <summary>User-imported icons only — bundled icons live inside the app assembly.</summary>
    public static string UserIconsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LevelUp", "Icons");

    public static IReadOnlyList<string> ListBundledIconFiles() => IconSpriteService.AllBundledFileNames;

    public static bool IsBundledIcon(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) &&
        IconSpriteService.AllBundledFileNames.Contains(Path.GetFileName(fileName), StringComparer.OrdinalIgnoreCase);

    public static string ImportIcon(string sourcePath)
    {
        Directory.CreateDirectory(UserIconsDirectory);
        var extension = Path.GetExtension(sourcePath);
        if (string.IsNullOrWhiteSpace(extension))
            extension = ".png";

        var fileName = Guid.NewGuid().ToString("N") + extension;
        var destination = Path.Combine(UserIconsDirectory, fileName);
        File.Copy(sourcePath, destination, overwrite: true);
        return fileName;
    }

    public static string? ResolveUserIconPath(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        var name = Path.GetFileName(fileName);
        var full = Path.Combine(UserIconsDirectory, name);
        return File.Exists(full) ? full : null;
    }

    public static string? CategoryIconPath(LevelUp.Domain.LevelUpData data, string category)
    {
        if (data.CategoryIconPaths.TryGetValue(category, out var path) &&
            (IsBundledIcon(path) || ResolveUserIconPath(path) is not null))
            return path;

        var activity = data.ActivityCatalog.FirstOrDefault(a =>
            a.Category.Equals(category, StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(a.IconImagePath));

        return activity?.IconImagePath;
    }
}
