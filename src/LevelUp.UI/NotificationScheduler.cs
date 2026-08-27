using System.Windows.Threading;
using LevelUp.Core;
using LevelUp.Domain;
using LevelUp.Infrastructure;

namespace LevelUp.UI;

public sealed class NotificationScheduler : IDisposable
{
    private readonly Func<IPlannerService> _plannerFactory;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly HashSet<string> _shown = [];

    public NotificationScheduler(Func<IPlannerService> plannerFactory)
    {
        _plannerFactory = plannerFactory;
        _timer.Tick += (_, _) => Tick();
    }

    public void Start()
    {
        _timer.Start();
        Tick();
    }

    public void Dispose() => _timer.Stop();

    private void Tick()
    {
        var planner = _plannerFactory();
        if (!planner.Data.App.EnableNotifications)
            return;

        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);

        foreach (var task in planner.Data.Tasks.Where(t => t.Date == today && !t.IsDone && !t.IsReserve))
        {
            if (!TimeOnly.TryParse(task.ScheduledTime, out var scheduled))
                continue;

            var activity = planner.GetActivity(task.ActivityId);
            var start = today.ToDateTime(scheduled);
            var accent = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom(activity?.Color ?? "#72E2B8")!;
            var icon = IconImageHelper.Load(activity?.IconImagePath, 64);

            if (activity?.ReminderMinutesBefore > 0)
            {
                var reminderAt = start.AddMinutes(-activity.ReminderMinutesBefore);
                var reminderKey = $"{task.Id}:reminder";
                if (now >= reminderAt && now < start && !_shown.Contains(reminderKey))
                {
                    _shown.Add(reminderKey);
                    ShowToast("Скоро активність", $"{task.Title} о {task.ScheduledTime}", accent);
                }
            }

            var dueKey = $"{task.Id}:due";
            if (now >= start && now <= start.AddMinutes(5) && !_shown.Contains(dueKey))
            {
                _shown.Add(dueKey);
                ShowAlert(task, activity, PickMotivation(planner.Data, activity), icon);
            }
        }
    }

    private static string PickMotivation(LevelUpData data, ActivityDefinition? activity)
    {
        var pool = data.Motivations
            .Where(m => string.IsNullOrWhiteSpace(m.Category) ||
                        m.Category.Equals(activity?.Category, StringComparison.OrdinalIgnoreCase))
            .Select(m => m.Text)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToList();

        if (pool.Count == 0)
            return "Час прокачати реальні навички.";

        return pool[Random.Shared.Next(pool.Count)];
    }

    private static void ShowToast(string title, string message, System.Windows.Media.Brush accent)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            var toast = new ToastNotificationWindow(title, message, accent);
            toast.ShowBottomRight();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            timer.Tick += (_, _) => { timer.Stop(); toast.Close(); };
            timer.Start();
        });
    }

    private static void ShowAlert(PlanTask task, ActivityDefinition? activity, string motivation, System.Windows.Media.ImageSource? icon)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            var alert = new AlertWindow(task, activity, motivation, icon);
            alert.ShowDialog();
        });
    }
}
