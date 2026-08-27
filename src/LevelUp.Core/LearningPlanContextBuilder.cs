using System.Text;
using LevelUp.Domain;

namespace LevelUp.Core;

public static class LearningPlanContextBuilder
{
    public static string Build(LearningPath path)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Напрям: {path.Name}");

        if (!string.IsNullOrWhiteSpace(path.Goal))
            builder.AppendLine($"Ціль: {path.Goal.Trim()}");

        if (!string.IsNullOrWhiteSpace(path.Level))
            builder.AppendLine($"Рівень: {path.Level.Trim()}");

        var completed = path.Topics
            .Where(x => x.IsCompleted)
            .OrderBy(x => x.SortOrder)
            .ToList();

        if (completed.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("Пройдені теми:");
            foreach (var topic in completed)
            {
                var line = $"- {topic.Title}";
                if (topic.CompletedOn is not null)
                    line += $" (завершено {topic.CompletedOn:dd.MM.yyyy})";
                if (!string.IsNullOrWhiteSpace(topic.Notes))
                    line += $": {topic.Notes.Trim()}";
                builder.AppendLine(line);
            }
        }
        else
        {
            builder.AppendLine();
            builder.AppendLine("Пройдені теми: ще немає.");
        }

        var current = path.Topics.FirstOrDefault(x => x.IsCurrent && !x.IsCompleted)
            ?? path.Topics.FirstOrDefault(x => !x.IsCompleted);

        if (current is not null)
        {
            builder.AppendLine();
            builder.AppendLine($"Поточна тема: {current.Title}");
        }

        var pending = path.Topics
            .Where(x => !x.IsCompleted && x != current)
            .OrderBy(x => x.SortOrder)
            .Select(x => x.Title)
            .ToList();

        if (pending.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("Ще не пройдено:");
            foreach (var title in pending)
                builder.AppendLine($"- {title}");
        }

        return builder.ToString().TrimEnd();
    }
}
