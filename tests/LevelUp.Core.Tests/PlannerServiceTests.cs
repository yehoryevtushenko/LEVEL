using LevelUp.Domain;
using Xunit;

namespace LevelUp.Core.Tests;

public sealed class PlannerServiceTests
{
    [Fact]
    public async Task InitializeAsync_seeds_catalog_and_current_week()
    {
        var store = new MemoryDataStore();
        var planner = new PlannerService(store);

        await planner.InitializeAsync();

        Assert.Equal(10, planner.Data.ActivityCatalog.Count);
        Assert.Contains(planner.Data.ActivityCatalog, x => x.Category == "Ukrainian");
        Assert.Contains(planner.Data.ActivityCatalog, x => x.Category == "German");
        Assert.Contains(planner.Data.ActivityCatalog, x => x.Category == "Gaming");
        Assert.NotEmpty(planner.Week());
        Assert.Contains(planner.Week(), x => x.IsReserve);
    }

    [Fact]
    public async Task ToggleAsync_marks_task_done_and_updates_completion()
    {
        var store = new MemoryDataStore();
        var planner = new PlannerService(store);
        await planner.InitializeAsync();

        var task = planner.Week().First(x => !x.IsReserve);
        await planner.ToggleAsync(task.Id, true);

        Assert.True(planner.Data.Tasks.First(x => x.Id == task.Id).IsDone);
        Assert.InRange(planner.CompletionRate(), 1, 100);
    }
}
