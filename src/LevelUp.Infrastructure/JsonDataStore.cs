using System.Text.Json;
using LevelUp.Core;
using LevelUp.Domain;
namespace LevelUp.Infrastructure;
public sealed class JsonDataStore(string dataDirectory) : IDataStore
{
    private readonly string _path=Path.Combine(dataDirectory,"levelup.json");
    private readonly string _backupPath=Path.Combine(dataDirectory,"levelup.json.bak");
    private static readonly JsonSerializerOptions Options=new(){WriteIndented=true};
    public async Task<LevelUpData> LoadAsync()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        if(!File.Exists(_path)) return Seed();
        await using var s=File.OpenRead(_path); return await JsonSerializer.DeserializeAsync<LevelUpData>(s,Options) ?? Seed();
    }
    public async Task SaveAsync(LevelUpData data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temporaryPath = _path + ".tmp";
        try
        {
            await using (var stream = File.Create(temporaryPath))
                await JsonSerializer.SerializeAsync(stream, data, Options);
            if (File.Exists(_path)) File.Copy(_path, _backupPath, true);
            File.Move(temporaryPath, _path, true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }
    private static LevelUpData Seed() => new(){Measurements=[new(){WeightKg=55,HeightCm=174,PullUps=0,PushUps=12,PlankSeconds=30}],Goals=[new(){Name="Постава та кор",Target="стабільна техніка",Progress=18,Accent="#73E0B8"},new(){Name="Форма",Target="65–68 кг · 10 підтягувань",Progress=8,Accent="#7BAAFF"},new(){Name="SQL → ASP.NET Core",Target="будувати власні проєкти",Progress=5,Accent="#CE9BFF"},new(){Name="Гітара",Target="Paranoid та Nirvana",Progress=10,Accent="#FFB86B"}]};
}
