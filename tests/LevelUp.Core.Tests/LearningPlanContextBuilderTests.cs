using LevelUp.Domain;
using Xunit;

namespace LevelUp.Core.Tests;

public sealed class LearningPlanContextBuilderTests
{
    [Fact]
    public void Build_includes_goal_level_and_topic_state()
    {
        var path = new LearningPath
        {
            Name = "C#",
            Goal = "Власні проєкти",
            Level = "початковий",
            Topics =
            [
                new() { Title = "Типи", SortOrder = 1, IsCompleted = true, CompletedOn = new DateOnly(2026, 8, 1) },
                new() { Title = "LINQ", SortOrder = 2, IsCurrent = true },
                new() { Title = "ASP.NET", SortOrder = 3 }
            ]
        };

        var text = LearningPlanContextBuilder.Build(path);

        Assert.Contains("Напрям: C#", text);
        Assert.Contains("Ціль: Власні проєкти", text);
        Assert.Contains("Рівень: початковий", text);
        Assert.Contains("Типи", text);
        Assert.Contains("Поточна тема: LINQ", text);
        Assert.Contains("ASP.NET", text);
    }
}
