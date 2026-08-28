using LevelUp.Core;
using LevelUp.Domain;

namespace LevelUp.Core.Tests;

internal sealed class MemoryDataStore : IDataStore
{
    public LevelUpData Data { get; set; } = new();

    public Task<LevelUpData> LoadAsync() => Task.FromResult(Data);

    public Task SaveAsync(LevelUpData data)
    {
        Data = data;
        return Task.CompletedTask;
    }
}
