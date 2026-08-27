using System.Collections.ObjectModel;
using System.Windows.Input;

namespace LevelUp.UI.Design;

/// <summary>Sample data for Visual Studio XAML designer only.</summary>
public sealed class PlannerDesignContext
{
    public PlannerDesignContext()
    {
        var monday = DateOnly.FromDateTime(DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7)));
        WeekOptions =
        [
            new WeekOption(monday.AddDays(-7)),
            new WeekOption(monday),
            new WeekOption(monday.AddDays(7)),
        ];
        SelectedWeek = WeekOptions[1];

        var task1 = new PlannerTaskDesignItem("SQL Server", "Практика: JOIN двох таблиць", "09:00", "45", "пн 04.08", "#72E2B8", "\uE943");
        var task2 = new PlannerTaskDesignItem("PowerShell", "Модуль для AD", "11:00", "30", "вт 05.08", "#B07EE8", "\uE8A5");
        WeekDays =
        [
            new PlannerDayDesignGroup("#2563EB", [task1]),
            new PlannerDayDesignGroup("#16A34A", [task2]),
        ];

        WeekHeatmap = [];
        var firstWeek = monday.AddDays(-7);
        for (var i = 0; i < 104; i++)
        {
            var start = firstWeek.AddDays(i * 7);
            var fill = start > monday
                ? WeekHeatmapPalette.FutureWeek
                : WeekHeatmapPalette.ForCompletion(i % 5 * 20);
            WeekHeatmap.Add(new WeekHeatmapCellVm(
                start,
                fill,
                $"{start:dd.MM.yyyy} — sample",
                _ => { })
            {
                IsSelected = start == monday
            });
        }
    }

    public ObservableCollection<WeekOption> WeekOptions { get; }
    public WeekOption SelectedWeek { get; }
    public ObservableCollection<PlannerDayDesignGroup> WeekDays { get; }
    public ObservableCollection<WeekHeatmapCellVm> WeekHeatmap { get; }
    public ICommand PreviousWeek { get; } = new RelayCommand(() => { });
    public ICommand NextWeek { get; } = new RelayCommand(() => { });
    public ICommand PreviousPlannerMonth { get; } = new RelayCommand(() => { });
    public ICommand NextPlannerMonth { get; } = new RelayCommand(() => { });
    public string PlannerMonthLabel { get; } = DateTime.Today.ToString("MMMM yyyy", new System.Globalization.CultureInfo("uk-UA"));
}

public sealed class PlannerDayDesignGroup
{
    public PlannerDayDesignGroup(string dayStripeColor, IReadOnlyList<PlannerTaskDesignItem> tasks)
    {
        DayStripeColor = dayStripeColor;
        Tasks = new ObservableCollection<PlannerTaskDesignItem>(tasks);
    }

    public string DayStripeColor { get; }
    public ObservableCollection<PlannerTaskDesignItem> Tasks { get; }
}

public sealed class PlannerTaskDesignItem
{
    public PlannerTaskDesignItem()
        : this("SQL Server", "Практика: JOIN двох таблиць", "09:00", "45", "пн 04.08", "#72E2B8", "\uE943")
    {
    }

    public PlannerTaskDesignItem(string activity, string title, string time, string duration, string date, string color, string icon)
    {
        ActivityName = activity;
        TitleInput = title;
        DescriptionInput = "Опис завдання для попереднього перегляду у Visual Studio.";
        TimeInput = time;
        DurationInput = duration;
        Date = date;
        Color = color;
        Icon = icon;
        SaveTask = new RelayCommand(() => { });
    }

    public string ActivityName { get; }
    public string TitleInput { get; set; }
    public string DescriptionInput { get; set; }
    public string TimeInput { get; set; }
    public string DurationInput { get; set; }
    public string Date { get; }
    public string Color { get; }
    public string Icon { get; }
    public bool Done { get; set; }
    public bool HasIconImage => false;
    public bool HasGlyphIcon => true;
    public object? IconImage => null;
    public ICommand SaveTask { get; }
    public string GuideUrlInput { get; set; } = "https://example.com/guide";
}
