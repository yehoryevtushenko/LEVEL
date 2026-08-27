using System.Text;
using LevelUp.Domain;

namespace LevelUp.Infrastructure;

public sealed class ObsidianExporter
{
    public async Task<string> ExportWeekAsync(LevelUpData data, DateOnly weekStart, string? vaultPath = null)
    {
        vaultPath ??= data.App.ObsidianVaultPath;
        if (string.IsNullOrWhiteSpace(vaultPath))
        {
            vaultPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Obsidian", "Level Up");
        }

        Directory.CreateDirectory(vaultPath);
        var file = Path.Combine(vaultPath, $"Level Up week {weekStart:yyyy-MM-dd}.md");
        var end = weekStart.AddDays(7);
        var text = new StringBuilder();
        text.AppendLine("---");
        text.AppendLine($"created: {DateTime.Now:yyyy-MM-dd HH:mm}");
        text.AppendLine($"week_start: {weekStart:yyyy-MM-dd}");
        text.AppendLine("tags: [level-up, weekly-plan]");
        text.AppendLine("---");
        text.AppendLine();
        text.AppendLine($"# Level Up — week of {weekStart:dd.MM.yyyy}");
        text.AppendLine();

        foreach (var day in data.Tasks
                     .Where(x => x.Date >= weekStart && x.Date < end)
                     .OrderBy(x => x.Date).ThenBy(x => x.ScheduledTime)
                     .GroupBy(x => x.Date))
        {
            text.AppendLine($"## {day.Key:dddd, dd MMMM}");
            foreach (var task in day)
            {
                var activity = data.ActivityCatalog.FirstOrDefault(a => a.Id == task.ActivityId);
                var tag = activity?.Category ?? task.Area.ToString();
                text.AppendLine($"- [{(task.IsDone ? "x" : " ")}] {task.ScheduledTime} — **{task.Title}** ({task.Minutes} min) #{tag}");
                if (!string.IsNullOrWhiteSpace(task.Detail))
                    text.AppendLine($"  {task.Detail}");
                if (!string.IsNullOrWhiteSpace(task.GuideUrl))
                    text.AppendLine($"  [guide]({task.GuideUrl})");
            }
            text.AppendLine();
        }

        await File.WriteAllTextAsync(file, text.ToString(), Encoding.UTF8);
        return file;
    }

    public Task<string> ExportCurrentWeekAsync(LevelUpData data) =>
        ExportWeekAsync(data, data.ActiveWeekStart);
}
