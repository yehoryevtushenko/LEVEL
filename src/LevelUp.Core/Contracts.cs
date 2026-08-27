using LevelUp.Domain;
namespace LevelUp.Core;
public interface IDataStore { Task<LevelUpData> LoadAsync(); Task SaveAsync(LevelUpData data); }
public interface IPlannerService
{
    LevelUpData Data { get; } Task InitializeAsync(); Task ToggleAsync(Guid taskId, bool done); Task UpdateTaskAsync(PlanTask task);
    Task AddActivityAsync(ActivityLog item); Task AddMeasurementAsync(Measurement item); Task SaveActivityCatalogAsync(); Task SaveLearningPathsAsync(); Task SaveDatabaseSettingsAsync(); Task ReloadAsync(); Task ResetAllProgressAsync(DateOnly anchorDate);
    IEnumerable<PlanTask> Today(); IEnumerable<PlanTask> Week(DateOnly? weekStart = null); Task EnsureWeekAsync(DateOnly weekStart); IEnumerable<ActivityPlanEntry> PlanForActivity(Guid? activityId, DateOnly start, int weeks); int CompletionRate(); int? CompletionRateForWeek(DateOnly weekStart); ActivityDefinition? GetActivity(Guid? id);
}
