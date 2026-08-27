using System.Text;
using LevelUp.Domain;

namespace LevelUp.Infrastructure;

public sealed class GoogleCalendarExporter
{
    public async Task<string> ExportWeekAsync(LevelUpData data, DateOnly weekStart, string? folder = null)
    {
        folder ??= data.App.GoogleCalendarFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "LevelUp", "Calendar");
        }

        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, $"levelup-{weekStart:yyyy-MM-dd}.ics");
        var end = weekStart.AddDays(7);
        var tasks = data.Tasks
            .Where(t => t.Date >= weekStart && t.Date < end && !t.IsReserve)
            .OrderBy(t => t.Date).ThenBy(t => t.ScheduledTime);

        var sb = new StringBuilder();
        sb.AppendLine("BEGIN:VCALENDAR");
        sb.AppendLine("VERSION:2.0");
        sb.AppendLine("PRODID:-//LevelUp//Planner//UK");
        sb.AppendLine("CALSCALE:GREGORIAN");
        sb.AppendLine("METHOD:PUBLISH");
        sb.AppendLine("X-WR-CALNAME:Level Up");

        foreach (var task in tasks)
        {
            var start = task.Date.ToDateTime(ParseTime(task.ScheduledTime));
            var endTime = start.AddMinutes(Math.Max(task.Minutes, 15));
            sb.AppendLine("BEGIN:VEVENT");
            sb.AppendLine($"UID:{task.Id}@levelup");
            sb.AppendLine($"DTSTAMP:{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}");
            sb.AppendLine($"DTSTART:{start:yyyyMMdd'T'HHmmss}");
            sb.AppendLine($"DTEND:{endTime:yyyyMMdd'T'HHmmss}");
            sb.AppendLine($"SUMMARY:{Escape(task.Title)}");
            sb.AppendLine($"DESCRIPTION:{Escape(task.Detail)}");
            sb.AppendLine($"CATEGORIES:{task.Area}");
            if (task.IsDone) sb.AppendLine("STATUS:COMPLETED");
            sb.AppendLine("END:VEVENT");
        }

        sb.AppendLine("END:VCALENDAR");
        await File.WriteAllTextAsync(file, sb.ToString(), Encoding.UTF8);
        return file;
    }

    private static TimeOnly ParseTime(string value) =>
        TimeOnly.TryParse(value, out var time) ? time : new TimeOnly(9, 0);

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace(";", "\\;", StringComparison.Ordinal)
            .Replace(",", "\\,", StringComparison.Ordinal)
            .Replace("\r\n", "\\n", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);
}
