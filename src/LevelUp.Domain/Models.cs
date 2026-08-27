namespace LevelUp.Domain;

public enum Area { Health, Strength, Bike, Study, Programming, Music, Recovery }
public enum ProgressionType { None, Topics, Repetitions, Duration, Distance }
public enum TransferRule { DoNotTransfer, ReserveBlock, ExtendNextSession }
public enum DatabaseProvider { Json, SqlServerExpress }

public sealed class ActivityDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int SortOrder { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Icon { get; set; } = "•";
    public string Color { get; set; } = "#72E2B8";
    public string Description { get; set; } = "";
    public ProgressionType ProgressionType { get; set; }
    public int DefaultDurationMinutes { get; set; } = 30;
    public TransferRule TransferRule { get; set; }
    public bool IncludeInStatistics { get; set; } = true;
    /// <summary>Relative path under %LOCALAPPDATA%/LevelUp/Icons</summary>
    public string IconImagePath { get; set; } = "";
    /// <summary>Minutes before scheduled time for subtle reminder. 0 = disabled.</summary>
    public int ReminderMinutesBefore { get; set; }
}

public sealed class PlanTask
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ActivityId { get; set; }
    public DateOnly Date { get; set; }
    public string Title { get; set; } = "";
    public string Detail { get; set; } = "";
    public Area Area { get; set; }
    public int Minutes { get; set; }
    public string ScheduledTime { get; set; } = "";
    // Retained only for compatibility with existing JSON. ActivityDefinition owns color now.
    public string Accent { get; set; } = "";
    public string GuideUrl { get; set; } = "";
    public bool IsDone { get; set; }
    public bool IsReserve { get; set; }
}

public sealed class LearningTopic
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsCurrent { get; set; }
    public DateOnly? CompletedOn { get; set; }
    public string Notes { get; set; } = "";
}

public sealed class LearningPath
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "📚";
    public string Color { get; set; } = "#C084FC";
    public string Goal { get; set; } = "";
    public string Level { get; set; } = "";
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string DeletedAtLabel => DeletedAt?.ToLocalTime().ToString("dd.MM.yyyy HH:mm", System.Globalization.CultureInfo.GetCultureInfo("uk-UA")) ?? "";
    public List<LearningTopic> Topics { get; set; } = [];
    public int CompletionPercent => Topics.Count == 0 ? 0 : (int)Math.Round(Topics.Count(x => x.IsCompleted) * 100d / Topics.Count);
}

public sealed class DatabaseSettings
{
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.Json;
    public string Server { get; set; } = @"(localdb)\MSSQLLocalDB";
    public string DatabaseName { get; set; } = "LevelUpDB";
    public bool WindowsAuthentication { get; set; } = true;
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public string? ActiveConnectionName { get; set; }
}

public sealed class SavedConnectionProfile
{
    public string Name { get; set; } = "";
    public string Server { get; set; } = @"(localdb)\MSSQLLocalDB";
    public string DatabaseName { get; set; } = "LevelUpDB";
    public bool WindowsAuthentication { get; set; } = true;
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";

    public void ApplyTo(DatabaseSettings settings)
    {
        settings.Server = Server;
        settings.DatabaseName = DatabaseName;
        settings.WindowsAuthentication = WindowsAuthentication;
        settings.UserName = UserName;
        settings.Password = Password;
        settings.ActiveConnectionName = Name;
    }

    public static SavedConnectionProfile From(DatabaseSettings settings, string name) => new()
    {
        Name = name,
        Server = settings.Server,
        DatabaseName = settings.DatabaseName,
        WindowsAuthentication = settings.WindowsAuthentication,
        UserName = settings.UserName,
        Password = settings.Password
    };
}

public sealed class MotivationQuote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Text { get; set; } = "";
    public string Category { get; set; } = "";
}

public sealed class AppSettings
{
    public bool MinimizeToTray { get; set; } = true;
    public bool EnableNotifications { get; set; } = true;
    public string ObsidianVaultPath { get; set; } = "";
    public string GoogleCalendarFolder { get; set; } = "";
    public string AiApiKey { get; set; } = "";
    public string AiModel { get; set; } = "";
    public string AiBaseUrl { get; set; } = "";
    public string LearningPlanSystemPrompt { get; set; } = "";
    public string LearningPlanUserPromptTemplate { get; set; } = "";
}

public sealed class Measurement { public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today); public decimal WeightKg { get; set; } public decimal HeightCm { get; set; } public int PullUps { get; set; } public int PushUps { get; set; } public int PlankSeconds { get; set; } public string Summary => $"Weight: {WeightKg} kg · Height: {HeightCm} cm · Pull-ups: {PullUps} · Push-ups: {PushUps} · Plank: {PlankSeconds} s"; }
public sealed class ActivityLog { public Guid Id { get; set; } = Guid.NewGuid(); public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today); public Area Area { get; set; } public int Minutes { get; set; } public string Note { get; set; } = ""; }
public sealed class ActivityPlanEntry { public DateOnly Date { get; set; } public string Title { get; set; } = ""; public int Minutes { get; set; } public string ScheduledTime { get; set; } = ""; public string Label => $"{Date:dd.MM.yyyy} · {ScheduledTime} · {Title} ({Minutes} хв)"; }
public sealed class Goal { public string Name { get; set; } = ""; public string Target { get; set; } = ""; public int Progress { get; set; } public string Accent { get; set; } = "#72E2B8"; }
public sealed class LevelUpData
{
    public int SchemaVersion { get; set; } = 2;
    public DateOnly ActiveWeekStart { get; set; }
    public List<PlanTask> Tasks { get; set; } = [];
    public List<Measurement> Measurements { get; set; } = [];
    public List<ActivityLog> Activities { get; set; } = [];
    public List<Goal> Goals { get; set; } = [];
    public List<ActivityDefinition> ActivityCatalog { get; set; } = [];
    public List<string> CustomIcons { get; set; } = [];
    public List<LearningPath> LearningPaths { get; set; } = [];
    public DatabaseSettings Database { get; set; } = new();
    public List<SavedConnectionProfile> SavedConnections { get; set; } = [];
    public Dictionary<string, string> CategoryColors { get; set; } = [];
    public Dictionary<string, string> CategoryIconPaths { get; set; } = [];
    public List<MotivationQuote> Motivations { get; set; } = [];
    public AppSettings App { get; set; } = new();
}
