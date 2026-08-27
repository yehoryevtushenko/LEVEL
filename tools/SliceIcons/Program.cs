using LevelUp.Infrastructure;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: SliceIcons <icons.png> <output-directory>");
    return 1;
}

var sprite = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);

if (!File.Exists(sprite))
{
    Console.Error.WriteLine($"Sprite not found: {sprite}");
    return 1;
}

Directory.CreateDirectory(output);
var created = IconSpriteService.SliceSprite(sprite, output);
Console.WriteLine($"Created {created.Count} icons in {output}");
return 0;
