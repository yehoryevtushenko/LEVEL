using LevelUp.Domain;
namespace LevelUp.Core;

public sealed class PlannerService(IDataStore store) : IPlannerService
{
    public static DateOnly DefaultProgressAnchorDate => new(2026, 8, 3);

    public LevelUpData Data { get; private set; } = new();
    public async Task InitializeAsync()
    {
        Data = await store.LoadAsync(); var changed = false;
        if (Data.ActivityCatalog.Count == 0) { Data.ActivityCatalog = Defaults.Activities(); changed = true; }
        if (Data.SchemaVersion < 3) { foreach (var activity in Data.ActivityCatalog) activity.Icon = ModernIcon(activity.Category); Data.SchemaVersion = 3; changed = true; }
        if (Data.SchemaVersion < 4)
        {
            if (Data.Motivations.Count == 0) Data.Motivations = DefaultMotivations();
            if (string.IsNullOrWhiteSpace(Data.App.ObsidianVaultPath))
                Data.App.ObsidianVaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Obsidian", "Level Up");
            Data.SchemaVersion = 4;
            changed = true;
        }
        foreach (var task in Data.Tasks)
            if (task.ActivityId is null) { task.ActivityId = ActivityFor(task.Area)?.Id; changed = true; }
        var monday = Monday(DateOnly.FromDateTime(DateTime.Today));
        if (Data.ActiveWeekStart != monday) { Data.ActiveWeekStart = monday; GenerateWeek(monday); changed = true; }
        if (changed) await store.SaveAsync(Data);
    }
    public IEnumerable<PlanTask> Today() { var today = DateOnly.FromDateTime(DateTime.Today); return Data.Tasks.Where(x => x.Date == today).OrderBy(x => x.IsReserve).ThenBy(x => x.ScheduledTime); }
    public IEnumerable<PlanTask> Week(DateOnly? weekStart = null) { var start = weekStart ?? Data.ActiveWeekStart; return Data.Tasks.Where(x => x.Date >= start && x.Date < start.AddDays(7)).OrderBy(x => x.Date).ThenBy(x => x.ScheduledTime); }
    public async Task EnsureWeekAsync(DateOnly weekStart) { var monday = Monday(weekStart); var count = Data.Tasks.Count; GenerateWeek(monday); if (Data.Tasks.Count != count) await store.SaveAsync(Data); }
    public IEnumerable<ActivityPlanEntry> PlanForActivity(Guid? activityId, DateOnly start, int weeks)
    {
        var activity = GetActivity(activityId); if (activity is null) return [];
        var monday = Monday(start); var entries = new List<ActivityPlanEntry>();
        for (var week = 0; week < weeks; week++) for (var day = 0; day < 7; day++)
        {
            var date = monday.AddDays(week * 7 + day); if (!IsScheduled(activity.Category, day)) continue;
            entries.Add(new ActivityPlanEntry { Date = date, Title = activity.Name, Minutes = activity.DefaultDurationMinutes, ScheduledTime = ScheduleTime(activity.Category) });
        }
        return entries;
    }
    public int CompletionRate() { var tasks = Week().Where(x => !x.IsReserve).ToList(); return tasks.Count == 0 ? 0 : (int)Math.Round(tasks.Count(x => x.IsDone) * 100d / tasks.Count); }
    public int? CompletionRateForWeek(DateOnly weekStart)
    {
        var start = Monday(weekStart);
        var tasks = Data.Tasks.Where(x => x.Date >= start && x.Date < start.AddDays(7) && !x.IsReserve).ToList();
        if (tasks.Count == 0)
            return null;

        return (int)Math.Round(tasks.Count(x => x.IsDone) * 100d / tasks.Count);
    }
    public ActivityDefinition? GetActivity(Guid? id) => id is null ? null : Data.ActivityCatalog.FirstOrDefault(x => x.Id == id);
    public Task ToggleAsync(Guid id, bool done) { Data.Tasks.First(x => x.Id == id).IsDone = done; return store.SaveAsync(Data); }
    public Task UpdateTaskAsync(PlanTask task) { if (!Data.Tasks.Any(x => x.Id == task.Id)) Data.Tasks.Add(task); return store.SaveAsync(Data); }
    public Task AddActivityAsync(ActivityLog item) { Data.Activities.Add(item); return store.SaveAsync(Data); }
    public Task AddMeasurementAsync(Measurement item) { Data.Measurements.RemoveAll(x => x.Date == item.Date); Data.Measurements.Add(item); return store.SaveAsync(Data); }
    public Task SaveActivityCatalogAsync() => store.SaveAsync(Data);
    public Task SaveLearningPathsAsync() => store.SaveAsync(Data);
    public Task SaveDatabaseSettingsAsync() => store.SaveAsync(Data);
    public async Task ReloadAsync() { Data = await store.LoadAsync(); }

    public async Task ResetAllProgressAsync(DateOnly anchorDate)
    {
        var monday = Monday(anchorDate);
        Data.Tasks.Clear();
        Data.Activities.Clear();
        Data.Measurements.Clear();
        Data.Goals.Clear();
        Data.LearningPaths.Clear();
        Data.ActivityCatalog = Defaults.Activities();
        for (var i = 0; i < Data.ActivityCatalog.Count; i++)
            Data.ActivityCatalog[i].SortOrder = i;

        Data.ActiveWeekStart = monday;
        GenerateWeek(monday);
        await store.SaveAsync(Data);
    }
    private ActivityDefinition? ActivityFor(Area area) => Data.ActivityCatalog.FirstOrDefault(x => x.Category == area.ToString());
    private void GenerateWeek(DateOnly monday)
    {
        if (Data.Tasks.Any(x => x.Date >= monday && x.Date < monday.AddDays(7))) return;
        for (var i = 0; i < 7; i++)
        {
            var day = monday.AddDays(i);
            Add(day, "Вода, зарядка та постава", "10 хв мобільності, шия та міжлопаткові м’язи", Area.Health, "10:30");
            Add(day, "SQL / C# — поточна тема", "Нова тема відкривається лише після засвоєння попередньої", Area.Programming, "12:00");
            Add(day, "Математика / німецька", "Навчальний блок без відволікань", Area.Study, "14:00");
            if (i is 0 or 3) Add(day, "Велосипед", "Помірний темп; пропуск не переноситься", Area.Bike, "17:00");
            if (i is 1 or 4 or 5) Add(day, "Силове тренування", "Кор, спина, негативні підтягування", Area.Strength, "17:00");
            if (i == 2) Add(day, "Легкий день і розтяжка", "Кульшові суглоби та відновлення", Area.Recovery, "17:00");
            if (i == 6) Add(day, "Відновлення", "Легка прогулянка, розтяжка та підготовка до нового тижня", Area.Recovery, "17:00");
            if (i is 1 or 5) Add(day, "Гітара", "Після пропуску додати 10–15 хв наступного разу", Area.Music, "19:00");
            Add(day, "Резервний блок", "Тільки для пропущених навчальних завдань", Area.Study, "20:00", true);
        }
        void Add(DateOnly date, string title, string detail, Area area, string time, bool reserve = false)
        {
            var activity = ActivityFor(area);
            Data.Tasks.Add(new PlanTask { Date = date, Title = title, Detail = detail, Area = area, ActivityId = activity?.Id, Minutes = activity?.DefaultDurationMinutes ?? 30, ScheduledTime = time, GuideUrl = DefaultGuide(area), IsReserve = reserve });
        }
    }
    private static DateOnly Monday(DateOnly d) => d.AddDays(-((int)d.DayOfWeek + 6) % 7);
    private static bool IsScheduled(string category, int day) => category switch { "Health" or "Programming" or "Study" => true, "Bike" => day is 0 or 3, "Strength" => day is 1 or 4 or 5, "Recovery" => day is 2 or 6, "Music" => day is 1 or 5, _ => false };
    private static string ScheduleTime(string category) => category switch { "Health" => "10:30", "Programming" => "12:00", "Study" => "14:00", "Bike" or "Strength" or "Recovery" => "17:00", "Music" => "19:00", _ => "—" };
    private static string ModernIcon(string category) => category switch { "Health" => "", "Strength" => "", "Bike" => "", "Study" => "", "Programming" => "", "Music" => "", "Recovery" => "", "Ukrainian" => "🇺🇦", "German" => "🇩🇪", "Gaming" => "", _ => "" };
    private static string DefaultGuide(Area area) => area switch { Area.Strength => "https://www.nhs.uk/live-well/exercise/strength-and-flex-exercise-plan-how-to-videos/", Area.Health or Area.Recovery => "https://www.nhs.uk/live-well/exercise/flexibility-exercises/", Area.Bike => "https://www.nhs.uk/live-well/exercise/", _ => "" };
    private static List<MotivationQuote> DefaultMotivations() =>
    [
        new() { Text = "Рівень не прокачається сам. +1 до дисципліни зараз.", Category = "" },
        new() { Text = "Boss fight з прокрастинацією — ти вже маєш build на перемогу.", Category = "" },
        new() { Text = "Квест доступний. Нагорода — реальний прогрес.", Category = "" },
        new() { Text = "Пауза в грі? Ідеальний момент для IRL-статів.", Category = "Health" },
        new() { Text = "Навичка прокачується тільки з практикою. Go!", Category = "Study" }
    ];
}

internal static class Defaults
{
    public static List<ActivityDefinition> Activities() => new()
    {
        A("Постава", "Health", "", "#5EEAD4", ProgressionType.Duration, TransferRule.DoNotTransfer, 20),
        A("Силове", "Strength", "", "#FB7185", ProgressionType.Repetitions, TransferRule.DoNotTransfer, 45),
        A("Велосипед", "Bike", "", "#60A5FA", ProgressionType.Distance, TransferRule.DoNotTransfer, 45),
        A("Навчання", "Study", "", "#FBBF24", ProgressionType.Topics, TransferRule.ReserveBlock, 45),
        A("Програмування", "Programming", "", "#C084FC", ProgressionType.Topics, TransferRule.DoNotTransfer, 45),
        A("Гітара", "Music", "", "#F472B6", ProgressionType.Duration, TransferRule.ExtendNextSession, 30),
        A("Відновлення", "Recovery", "", "#94A3B8", ProgressionType.Duration, TransferRule.DoNotTransfer, 25),
        A("Українська школа", "Ukrainian", "🇺🇦", "#FACC15", ProgressionType.Topics, TransferRule.ReserveBlock, 45),
        A("Німецька школа", "German", "🇩🇪", "#93C5FD", ProgressionType.Topics, TransferRule.ReserveBlock, 45),
        A("Ігри", "Gaming", "", "#A78BFA", ProgressionType.Duration, TransferRule.DoNotTransfer, 30)
    };
    private static ActivityDefinition A(string name, string category, string icon, string color, ProgressionType progression, TransferRule transfer, int minutes, int reminder = 5) => new() { Name = name, Category = category, Icon = icon, Color = color, Description = name, ProgressionType = progression, TransferRule = transfer, DefaultDurationMinutes = minutes, IncludeInStatistics = true, ReminderMinutesBefore = reminder };
}
