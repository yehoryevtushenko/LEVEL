using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using LevelUp.Core;
using LevelUp.Domain;
using LevelUp.Infrastructure;

namespace LevelUp.UI;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private const int HeatmapWeekCount = 104;
    private readonly AdaptiveDataStore _store;
    private readonly IPlannerService _planner;
    public IPlannerService Planner => _planner;
    private readonly SqlServerDatabaseService _database = new();
    private readonly SqlInstanceDiscoveryService _instanceDiscovery = new();
    private readonly ObsidianExporter _obsidian = new();
    private readonly GoogleCalendarExporter _googleCalendar = new();
    private string _page = "Dashboard"; private ActivityDefinition? _selectedActivity; private LearningPath? _selectedPath; private WeekOption? _selectedWeek;
    private SavedConnectionProfile? _selectedSavedConnection;
    private string _connectionProfileName = "";
    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<TaskItemVm> Today { get; } = []; public ObservableCollection<PlannerDayGroupVm> WeekDays { get; } = []; public ObservableCollection<ActivityDefinition> Catalog { get; } = [];     public ObservableCollection<LearningPath> LearningPaths { get; } = []; public ObservableCollection<LearningPath> TrashedLearningPaths { get; } = []; public ObservableCollection<ActivityPlanEntry> ActivityPlan { get; } = []; public ObservableCollection<WeekOption> WeekOptions { get; } = []; public ObservableCollection<WeekHeatmapCellVm> WeekHeatmap { get; } = [];
    public ObservableCollection<string> SqlInstances { get; } = [];
    public ObservableCollection<SavedConnectionProfile> SavedConnections { get; } = [];
    public ObservableCollection<IconOptionVm> ImageIcons { get; } = [];
    private string _newPathName = "";
    private string _newPathGoal = "";
    private string _newPathLevel = "";
    public string NewPathName { get => _newPathName; set { _newPathName = value; Changed(); } }
    public string NewPathGoal { get => _newPathGoal; set { _newPathGoal = value; Changed(); } }
    public string NewPathLevel { get => _newPathLevel; set { _newPathLevel = value; Changed(); } }
    public string SelectedPathContext => SelectedPath is null ? "" : LearningPlanContextBuilder.Build(SelectedPath);
    public bool IsLearningTrashOpen { get; private set; }
    public string LearningTrashButtonLabel => IsLearningTrashOpen ? "← До напрямів" : TrashedLearningPaths.Count > 0 ? $"Корзина ({TrashedLearningPaths.Count})" : "Корзина";
    public ObservableCollection<LearningPath> ActiveLearningPathList => IsLearningTrashOpen ? TrashedLearningPaths : LearningPaths;
    public string AiSettingsStatus { get; private set; } = "";
    private IconOptionVm? _selectedImageIcon;
    public IconOptionVm? SelectedImageIcon
    {
        get => _selectedImageIcon;
        set
        {
            if (_selectedImageIcon == value)
                return;

            _selectedImageIcon = value;
            if (SelectedActivity is not null && value is not null)
            {
                SelectedActivity.IconImagePath = value.FileName;
                _planner.Data.CategoryIconPaths[SelectedActivity.Category] = value.FileName;
                SaveCatalog();
            }

            Changed();
        }
    }
    public Array ProgressionTypes => Enum.GetValues(typeof(ProgressionType)); public Array TransferRules => Enum.GetValues(typeof(TransferRule)); public Array DatabaseProviders => Enum.GetValues(typeof(DatabaseProvider));
    public string Page { get => _page; set { _page = value; Changed(); foreach (var name in new[] { nameof(IsDashboard), nameof(IsPlanner), nameof(IsCatalog), nameof(IsLearning), nameof(IsSettings), nameof(PageTitle) }) Changed(name); } }
    public bool IsDashboard => Page == "Dashboard"; public bool IsPlanner => Page == "Planner"; public bool IsCatalog => Page == "Catalog"; public bool IsLearning => Page == "Learning"; public bool IsSettings => Page == "Settings";
    public string PageTitle => Page switch { "Dashboard" => "Огляд", "Planner" => "Планування", "Catalog" => "Довідник активностей", "Learning" => "Навчальні траєкторії", "Settings" => "Налаштування", _ => Page };
    public string TodayLabel => DateTime.Today.ToString("dddd, dd MMMM", new System.Globalization.CultureInfo("uk-UA")); public int Completion => _planner.CompletionRate(); public string CompletionLabel => $"{Completion}% виконано цього тижня";
    public string PlannerMonthLabel => SelectedWeek?.Start.ToString("MMMM yyyy", new System.Globalization.CultureInfo("uk-UA")) ?? "";
    public ActivityDefinition? SelectedActivity
    {
        get => _selectedActivity;
        set
        {
            _selectedActivity = value;
            Changed();
            SyncSelectedImageIcon();
            RefreshActivityPlan();
        }
    }
    public LearningPath? SelectedPath
    {
        get => _selectedPath;
        set
        {
            _selectedPath = value;
            Changed();
            Changed(nameof(SelectedPathContext));
        }
    }
    public WeekOption? SelectedWeek
    {
        get => _selectedWeek;
        set
        {
            if (_selectedWeek == value)
                return;

            _selectedWeek = value;
            Changed();
            Changed(nameof(PlannerMonthLabel));
            UpdateWeekHeatmapSelection();
            _ = LoadSelectedWeekAsync();
        }
    }
    public SavedConnectionProfile? SelectedSavedConnection
    {
        get => _selectedSavedConnection;
        set
        {
            _selectedSavedConnection = value;
            if (value is not null)
            {
                value.ApplyTo(Database);
                Database.Provider = DatabaseProvider.SqlServerExpress;
                ConnectionProfileName = value.Name;
                Changed(nameof(Database));
                Changed(nameof(SelectedSqlInstance));
            }
            Changed();
        }
    }
    public string ConnectionProfileName { get => _connectionProfileName; set { _connectionProfileName = value; Changed(); } }
    public string SelectedSqlInstance
    {
        get => Database.Server;
        set
        {
            if (Database.Server == value) return;
            Database.Server = value;
            Changed();
            Changed(nameof(SelectedSqlInstance));
        }
    }
    public DatabaseSettings Database => _planner.Data.Database;
    public AppSettings App => _planner.Data.App;
    public string DatabaseStatus { get; private set; } = "JSON — локальне надійне збереження за замовчуванням.";
    public string ObsidianStatus { get; private set; } = "Експортуйте поточний тиждень у ваш Obsidian vault.";
    public string GoogleCalendarStatus { get; private set; } = "Експорт .ics для імпорту в Google Calendar.";
    public ICommand GoDashboard { get; } public ICommand GoPlanner { get; } public ICommand GoCatalog { get; } public ICommand GoLearning { get; } public ICommand GoSettings { get; } public ICommand PreviousWeek { get; } public ICommand NextWeek { get; } public ICommand PreviousPlannerMonth { get; } public ICommand NextPlannerMonth { get; }
    public ICommand AddActivity { get; } public ICommand DuplicateActivity { get; } public ICommand DeleteActivity { get; } public ICommand MoveActivityUp { get; } public ICommand MoveActivityDown { get; } public ICommand SaveActivity { get; } public ICommand PickActivityColor { get; }
    public ICommand CompleteTopic { get; } public ICommand SaveIconSettings { get; } public ICommand ExportObsidian { get; }
    public ICommand AddLearningPath { get; } public ICommand TrashLearningPath { get; } public ICommand ToggleLearningTrash { get; } public ICommand RestoreLearningPath { get; } public ICommand DeleteLearningPathPermanently { get; } public ICommand SaveAiSettings { get; } public ICommand SaveDatabase { get; } public ICommand TestDatabase { get; } public ICommand CreateDatabase { get; } public ICommand CreateTables { get; } public ICommand MigrateJson { get; }
    public ICommand RefreshSqlInstances { get; } public ICommand SaveConnectionProfile { get; } public ICommand ConnectAndEnsureSchema { get; }
    public ICommand PickActivityImage { get; } public ICommand ExportGoogleCalendar { get; } public ICommand SaveAppSettings { get; } public ICommand ResetAllProgress { get; }
    public string ResetProgressStatus { get; private set; } = "";
    public MainViewModel()
    {
        var local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LevelUp", "Data");
        _store = new AdaptiveDataStore(local);
        _planner = new PlannerService(_store);
        GoDashboard = new RelayCommand(() => Page = "Dashboard"); GoPlanner = new RelayCommand(() => Page = "Planner"); GoCatalog = new RelayCommand(() => Page = "Catalog"); GoLearning = new RelayCommand(() => Page = "Learning"); GoSettings = new RelayCommand(() => Page = "Settings"); PreviousWeek = new RelayCommand(() => MoveWeek(-1)); NextWeek = new RelayCommand(() => MoveWeek(1)); PreviousPlannerMonth = new RelayCommand(() => MovePlannerMonth(-1)); NextPlannerMonth = new RelayCommand(() => MovePlannerMonth(1));
        AddActivity = new RelayCommand(AddCatalogActivity); DuplicateActivity = new RelayCommand(DuplicateCatalogActivity); DeleteActivity = new RelayCommand(DeleteCatalogActivity); MoveActivityUp = new RelayCommand(() => MoveActivity(-1)); MoveActivityDown = new RelayCommand(() => MoveActivity(1)); SaveActivity = new RelayCommand(SaveCatalog); PickActivityColor = new RelayCommand(PickColor);
        CompleteTopic = new RelayCommand<LearningTopic>(Complete); SaveIconSettings = new RelayCommand(SaveCatalog); ExportObsidian = new RelayCommand(ExportCurrentWeekToObsidian);
        AddLearningPath = new RelayCommand(AddPath); TrashLearningPath = new RelayCommand(TrashPath);
        ToggleLearningTrash = new RelayCommand(ToggleLearningTrashView);
        RestoreLearningPath = new RelayCommand(RestorePath);
        DeleteLearningPathPermanently = new RelayCommand(DeletePathPermanently);
        SaveAiSettings = new RelayCommand(SaveAi);         SaveDatabase = new RelayCommand(SaveDb); TestDatabase = new RelayCommand(TestDb); CreateDatabase = new RelayCommand(CreateDb); CreateTables = new RelayCommand(CreateDbTables); MigrateJson = new RelayCommand(Migrate);
        RefreshSqlInstances = new RelayCommand(RefreshInstances); SaveConnectionProfile = new RelayCommand(SaveProfile); ConnectAndEnsureSchema = new RelayCommand(ConnectEnsureSchema);
        PickActivityImage = new RelayCommand(PickImage); ExportGoogleCalendar = new RelayCommand(ExportGoogle); SaveAppSettings = new RelayCommand(SaveApp);
        ResetAllProgress = new RelayCommand(ResetProgress);
    }
    public async Task InitializeAsync()
    {
        await _planner.InitializeAsync();
        var catalogRestored = IconSpriteService.EnsureCatalogActivities(_planner.Data);
        if (_planner.Data.SchemaVersion < 7 || catalogRestored)
        {
            IconSpriteService.ApplyToCatalog(_planner.Data);
            _planner.Data.SchemaVersion = 7;
            await _planner.SaveActivityCatalogAsync();
        }

        LoadImageIcons();
        foreach (var item in _planner.Data.ActivityCatalog.OrderBy(x => x.SortOrder)) Catalog.Add(item);
        RefreshLearningPaths();
        foreach (var profile in _planner.Data.SavedConnections) SavedConnections.Add(profile);
        RefreshInstances();
        RestoreDatabaseSettings();
        BuildWeekOptions();
        BuildWeekHeatmap();
        SelectedActivity = Catalog.FirstOrDefault();
        SelectedPath = LearningPaths.FirstOrDefault();
        await LoadSelectedWeekAsync();
    }

    private void RefreshLearningPaths()
    {
        LearningPaths.Clear();
        TrashedLearningPaths.Clear();
        foreach (var path in _planner.Data.LearningPaths.Where(x => !x.IsDeleted).OrderBy(x => x.Name))
            LearningPaths.Add(path);
        foreach (var path in _planner.Data.LearningPaths.Where(x => x.IsDeleted).OrderByDescending(x => x.DeletedAt))
            TrashedLearningPaths.Add(path);

        Changed(nameof(LearningTrashButtonLabel));
        Changed(nameof(ActiveLearningPathList));

        if (SelectedPath is not null && SelectedPath.IsDeleted && !IsLearningTrashOpen)
            SelectedPath = LearningPaths.FirstOrDefault();
        else if (SelectedPath is not null && !SelectedPath.IsDeleted && IsLearningTrashOpen)
            SelectedPath = TrashedLearningPaths.FirstOrDefault();
        else if (SelectedPath is not null)
        {
            var collection = IsLearningTrashOpen ? TrashedLearningPaths : LearningPaths;
            if (!collection.Contains(SelectedPath))
                SelectedPath = collection.FirstOrDefault(x => x.Id == SelectedPath.Id) ?? collection.FirstOrDefault();
        }
    }

    private async void AddPath()
    {
        var name = NewPathName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return;

        var path = new LearningPath
        {
            Name = name,
            Goal = NewPathGoal.Trim(),
            Level = NewPathLevel.Trim(),
            Icon = "📚",
            Color = "#C084FC"
        };

        _planner.Data.LearningPaths.Add(path);
        LearningPaths.Add(path);
        SelectedPath = path;
        NewPathName = "";
        NewPathGoal = "";
        NewPathLevel = "";
        await _planner.SaveLearningPathsAsync();
        Changed(nameof(SelectedPathContext));
    }

    private async void TrashPath()
    {
        if (SelectedPath is null || SelectedPath.IsDeleted)
            return;

        SelectedPath.IsDeleted = true;
        SelectedPath.DeletedAt = DateTimeOffset.UtcNow;
        RefreshLearningPaths();
        SelectedPath = LearningPaths.FirstOrDefault();
        await _planner.SaveLearningPathsAsync();
        Changed(nameof(SelectedPathContext));
    }

    private void ToggleLearningTrashView()
    {
        IsLearningTrashOpen = !IsLearningTrashOpen;
        Changed(nameof(IsLearningTrashOpen));
        Changed(nameof(LearningTrashButtonLabel));
        Changed(nameof(ActiveLearningPathList));
        SelectedPath = IsLearningTrashOpen
            ? TrashedLearningPaths.FirstOrDefault()
            : LearningPaths.FirstOrDefault();
        Changed(nameof(SelectedPathContext));
    }

    private async void RestorePath()
    {
        if (SelectedPath is null || !SelectedPath.IsDeleted)
            return;

        var id = SelectedPath.Id;
        SelectedPath.IsDeleted = false;
        SelectedPath.DeletedAt = null;
        await _planner.SaveLearningPathsAsync();
        IsLearningTrashOpen = false;
        Changed(nameof(IsLearningTrashOpen));
        RefreshLearningPaths();
        SelectedPath = LearningPaths.FirstOrDefault(x => x.Id == id);
        Changed(nameof(SelectedPathContext));
    }

    private async void DeletePathPermanently()
    {
        if (SelectedPath is null || !SelectedPath.IsDeleted)
            return;

        var name = SelectedPath.Name;
        var confirm = System.Windows.MessageBox.Show(
            $"Видалити «{name}» назавжди? Теми та прогрес цього напряму буде втрачено.",
            "Підтвердження",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);
        if (confirm != System.Windows.MessageBoxResult.Yes)
            return;

        _planner.Data.LearningPaths.Remove(SelectedPath);
        await _planner.SaveLearningPathsAsync();
        RefreshLearningPaths();
        SelectedPath = TrashedLearningPaths.FirstOrDefault();
        if (TrashedLearningPaths.Count == 0)
        {
            IsLearningTrashOpen = false;
            Changed(nameof(IsLearningTrashOpen));
            SelectedPath = LearningPaths.FirstOrDefault();
        }

        Changed(nameof(LearningTrashButtonLabel));
        Changed(nameof(ActiveLearningPathList));
        Changed(nameof(SelectedPathContext));
    }

    private async void SaveAi()
    {
        await _planner.SaveDatabaseSettingsAsync();
        AiSettingsStatus = string.IsNullOrWhiteSpace(App.AiApiKey)
            ? "Налаштування AI збережено. Ключ API не задано."
            : "Налаштування AI збережено.";
        Changed(nameof(AiSettingsStatus));
    }
    private void LoadImageIcons()
    {
        ImageIcons.Clear();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in ActivityIconService.ListBundledIconFiles())
        {
            if (!seen.Add(file))
                continue;

            ImageIcons.Add(new IconOptionVm
            {
                FileName = file,
                Label = HumanizeIconName(file),
                Preview = IconImageHelper.Load(file, 48)
            });
        }

        if (Directory.Exists(ActivityIconService.UserIconsDirectory))
        {
            foreach (var full in Directory.GetFiles(ActivityIconService.UserIconsDirectory, "*.png"))
            {
                var file = Path.GetFileName(full);
                if (!seen.Add(file))
                    continue;

                ImageIcons.Add(new IconOptionVm
                {
                    FileName = file,
                    Label = HumanizeIconName(file),
                    Preview = IconImageHelper.Load(file, 48)
                });
            }
        }
    }

    private void SyncSelectedImageIcon()
    {
        _selectedImageIcon = SelectedActivity is null
            ? null
            : ImageIcons.FirstOrDefault(x =>
                x.FileName.Equals(SelectedActivity.IconImagePath, StringComparison.OrdinalIgnoreCase));
        Changed(nameof(SelectedImageIcon));
    }

    private static string HumanizeIconName(string fileName) =>
        Path.GetFileNameWithoutExtension(fileName) switch
        {
            "health" => "Здоров'я",
            "strength" => "Сила",
            "bike" => "Велосипед",
            "music" => "Музика",
            "programming" => "Програмування",
            "recovery" => "Відновлення",
            "study" => "Навчання",
            "german" => "Німецька",
            "ukrainian" => "Українська",
            "gaming" => "Ігри",
            "" => fileName,
            var name => name.Length == 1 ? name.ToUpperInvariant() : char.ToUpper(name[0]) + name[1..]
        };

    private void BuildWeekOptions(DateOnly? selectWeekStart = null)
    {
        WeekOptions.Clear();
        var currentMonday = Monday(DateOnly.FromDateTime(DateTime.Today));
        var focusMonday = selectWeekStart is null ? currentMonday : Monday(selectWeekStart.Value);
        var firstWeek = currentMonday.AddDays(-7);
        var starts = new HashSet<DateOnly>();

        for (var i = 0; i < HeatmapWeekCount; i++)
            starts.Add(firstWeek.AddDays(i * 7));

        starts.Add(focusMonday);

        foreach (var task in _planner.Data.Tasks)
            starts.Add(Monday(task.Date));

        foreach (var start in starts.OrderBy(x => x))
            WeekOptions.Add(new WeekOption(start));

        _selectedWeek = WeekOptions.FirstOrDefault(w => w.Start == focusMonday)
            ?? WeekOptions.LastOrDefault(w => w.Start <= focusMonday)
            ?? WeekOptions.FirstOrDefault();
        Changed(nameof(SelectedWeek));
    }
    private void Refresh()
    {
        Today.Clear();
        foreach (var task in _planner.Today())
            Today.Add(CreateTaskVm(task));
        WeekDays.Clear();
        foreach (var group in _planner.Week(SelectedWeek?.Start)
                     .GroupBy(t => t.Date)
                     .OrderBy(g => g.Key))
        {
            WeekDays.Add(new PlannerDayGroupVm(
                group.Key,
                group.Select(CreateTaskVm).ToList()));
        }
        RefreshWeekHeatmapColors();
        Changed(nameof(Completion));
        Changed(nameof(CompletionLabel));
    }

    private void BuildWeekHeatmap()
    {
        WeekHeatmap.Clear();
        var currentMonday = Monday(DateOnly.FromDateTime(DateTime.Today));
        var firstWeek = currentMonday.AddDays(-7);

        for (var i = 0; i < HeatmapWeekCount; i++)
        {
            var start = firstWeek.AddDays(i * 7);
            WeekHeatmap.Add(CreateHeatmapCell(start, currentMonday));
        }

        UpdateWeekHeatmapSelection();
    }

    private WeekHeatmapCellVm CreateHeatmapCell(DateOnly start, DateOnly currentMonday)
    {
        System.Windows.Media.Brush fill;
        string toolTip;
        if (start > currentMonday)
        {
            fill = WeekHeatmapPalette.FutureWeek;
            toolTip = $"{FormatWeekLabel(start)} — майбутній";
        }
        else
        {
            var rate = _planner.CompletionRateForWeek(start) ?? 0;
            fill = WeekHeatmapPalette.ForCompletion(rate);
            toolTip = $"{FormatWeekLabel(start)} — {rate}% виконано";
        }

        return new WeekHeatmapCellVm(start, fill, toolTip, SelectHeatmapWeekCell);
    }

    private void RefreshWeekHeatmapColors()
    {
        var currentMonday = Monday(DateOnly.FromDateTime(DateTime.Today));
        foreach (var cell in WeekHeatmap)
        {
            if (cell.Start > currentMonday)
            {
                cell.Fill = WeekHeatmapPalette.FutureWeek;
                continue;
            }

            var rate = _planner.CompletionRateForWeek(cell.Start) ?? 0;
            cell.Fill = WeekHeatmapPalette.ForCompletion(rate);
        }
    }

    private void UpdateWeekHeatmapSelection()
    {
        foreach (var cell in WeekHeatmap)
            cell.IsSelected = cell.Start.AddDays(-7) == SelectedWeek?.Start;
    }

    private void SelectHeatmapWeekCell(WeekHeatmapCellVm cell)
    {
        var targetStart = cell.Start.AddDays(-7);
        var option = WeekOptions.FirstOrDefault(w => w.Start == targetStart);
        if (option is null)
        {
            WeekOptions.Add(new WeekOption(targetStart));
            var ordered = WeekOptions.OrderBy(w => w.Start).ToList();
            WeekOptions.Clear();
            foreach (var week in ordered)
                WeekOptions.Add(week);
            option = WeekOptions.First(w => w.Start == targetStart);
        }

        SelectedWeek = option;
    }

    private static string FormatWeekLabel(DateOnly start) =>
        $"{start:dd.MM.yyyy} — {start.AddDays(6):dd.MM.yyyy}";

    private TaskItemVm CreateTaskVm(PlanTask task)
    {
        var activity = _planner.GetActivity(task.ActivityId);
        var category = activity?.Category ?? task.Area.ToString();
        var imagePath = activity?.IconImagePath;
        if (string.IsNullOrWhiteSpace(imagePath))
            imagePath = ActivityIconService.CategoryIconPath(_planner.Data, category);
        return new TaskItemVm(task, activity, imagePath, Toggle, SaveTask);
    }
    private async Task LoadSelectedWeekAsync() { if (SelectedWeek is null) return; await _planner.EnsureWeekAsync(SelectedWeek.Start); Refresh(); }
    private void MoveWeek(int offset) { if (SelectedWeek is null) return; var index = WeekOptions.IndexOf(SelectedWeek); var target = index + offset; if (target >= 0 && target < WeekOptions.Count) SelectedWeek = WeekOptions[target]; }

    private void MovePlannerMonth(int delta)
    {
        if (SelectedWeek is null)
            return;

        var anchor = SelectedWeek.Start.AddMonths(delta);
        var match = WeekOptions
            .Where(w => w.Start.Year == anchor.Year && w.Start.Month == anchor.Month)
            .OrderBy(w => w.Start)
            .FirstOrDefault()
            ?? WeekOptions.OrderBy(w => w.Start).FirstOrDefault(w => w.Start >= anchor)
            ?? WeekOptions.OrderByDescending(w => w.Start).FirstOrDefault(w => w.Start <= anchor);

        if (match is not null)
            SelectedWeek = match;
    }
    private void RefreshActivityPlan() { ActivityPlan.Clear(); if (SelectedActivity is null) return; foreach (var item in _planner.PlanForActivity(SelectedActivity.Id, DateOnly.FromDateTime(DateTime.Today), 104)) ActivityPlan.Add(item); }
    private async void Toggle(TaskItemVm task) { await _planner.ToggleAsync(task.Model.Id, task.Done); Refresh(); }
    private async void SaveTask(TaskItemVm task) { await _planner.UpdateTaskAsync(task.Model); Refresh(); }
    private void AddCatalogActivity() { var item = new ActivityDefinition { Name = "Нова активність", Category = "Study", Icon = "✦", Color = "#72E2B8", Description = "Опишіть активність", SortOrder = Catalog.Count, DefaultDurationMinutes = 30, ProgressionType = ProgressionType.None, TransferRule = TransferRule.DoNotTransfer }; Catalog.Add(item); _planner.Data.ActivityCatalog.Add(item); SelectedActivity = item; }
    private void DuplicateCatalogActivity() { if (SelectedActivity is null) return; var copy = new ActivityDefinition { Name = SelectedActivity.Name + " (копія)", Category = SelectedActivity.Category, Icon = SelectedActivity.Icon, IconImagePath = SelectedActivity.IconImagePath, Color = SelectedActivity.Color, Description = SelectedActivity.Description, DefaultDurationMinutes = SelectedActivity.DefaultDurationMinutes, ProgressionType = SelectedActivity.ProgressionType, TransferRule = SelectedActivity.TransferRule, IncludeInStatistics = SelectedActivity.IncludeInStatistics, ReminderMinutesBefore = SelectedActivity.ReminderMinutesBefore, SortOrder = Catalog.Count }; Catalog.Add(copy); _planner.Data.ActivityCatalog.Add(copy); SelectedActivity = copy; }
    private void DeleteCatalogActivity() { if (SelectedActivity is null || Catalog.Count == 1) return; _planner.Data.Tasks.Where(x => x.ActivityId == SelectedActivity.Id).ToList().ForEach(x => x.ActivityId = null); _planner.Data.ActivityCatalog.Remove(SelectedActivity); Catalog.Remove(SelectedActivity); SelectedActivity = Catalog.FirstOrDefault(); SaveCatalog(); }
    private void MoveActivity(int direction) { if (SelectedActivity is null) return; var index = Catalog.IndexOf(SelectedActivity); var target = index + direction; if (target < 0 || target >= Catalog.Count) return; Catalog.Move(index, target); for (var i = 0; i < Catalog.Count; i++) Catalog[i].SortOrder = i; SaveCatalog(); }
    private async void SaveCatalog()
    {
        await _planner.SaveActivityCatalogAsync();
        ShowSqlWarningIfAny();
        Refresh();
    }
    private void PickColor() { if (SelectedActivity is null) return; using var dialog = new System.Windows.Forms.ColorDialog { Color = System.Drawing.ColorTranslator.FromHtml(SelectedActivity.Color) }; if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) { SelectedActivity.Color = System.Drawing.ColorTranslator.ToHtml(dialog.Color); Changed(nameof(SelectedActivity)); } }
    private async void Complete(LearningTopic? topic)
    {
        if (topic is null)
            return;

        topic.IsCompleted = !topic.IsCompleted;
        topic.CompletedOn = topic.IsCompleted ? DateOnly.FromDateTime(DateTime.Today) : null;
        var path = LearningPaths.FirstOrDefault(x => x.Topics.Contains(topic));
        if (path is not null)
        {
            foreach (var t in path.Topics)
                t.IsCurrent = false;
            var nextTopic = path.Topics.FirstOrDefault(x => !x.IsCompleted);
            if (nextTopic is not null)
                nextTopic.IsCurrent = true;
        }

        await _planner.SaveLearningPathsAsync();
        Changed(nameof(SelectedPath));
        Changed(nameof(SelectedPathContext));
    }
    private async void SaveDb()
    {
        if (Database.Provider == DatabaseProvider.Json)
            Database.ActiveConnectionName = null;

        await _planner.SaveDatabaseSettingsAsync();
        UpdateDatabaseStatusLabel();
        DatabaseStatus = "Налаштування бази даних збережено. " + DatabaseStatus;
        Changed(nameof(DatabaseStatus));
    }
    private void RestoreDatabaseSettings()
    {
        if (!string.IsNullOrWhiteSpace(Database.ActiveConnectionName))
        {
            var profile = SavedConnections.FirstOrDefault(x =>
                x.Name.Equals(Database.ActiveConnectionName, StringComparison.OrdinalIgnoreCase));
            if (profile is not null)
            {
                _selectedSavedConnection = profile;
                profile.ApplyTo(Database);
                ConnectionProfileName = profile.Name;
                Changed(nameof(SelectedSavedConnection));
            }
        }

        Changed(nameof(Database));
        Changed(nameof(SelectedSqlInstance));
        UpdateDatabaseStatusLabel();
    }

    private void UpdateDatabaseStatusLabel()
    {
        DatabaseStatus = Database.Provider switch
        {
            DatabaseProvider.Json => "Сховище: JSON (локальний файл).",
            DatabaseProvider.SqlServerExpress =>
                $"Сховище: SQL — {Database.Server} / {Database.DatabaseName}",
            _ => DatabaseStatus
        };
    }

    private void RefreshInstances()
    {
        SqlInstances.Clear();
        foreach (var instance in _instanceDiscovery.DiscoverLocalInstances())
            SqlInstances.Add(instance);

        if (!SqlInstances.Any(x => x.Equals(Database.Server, StringComparison.OrdinalIgnoreCase)))
            SqlInstances.Insert(0, Database.Server);
    }
    private async void SaveProfile()
    {
        var name = ConnectionProfileName.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            DatabaseStatus = "Введіть назву профілю підключення.";
            Changed(nameof(DatabaseStatus));
            return;
        }

        var profile = SavedConnectionProfile.From(Database, name);
        var existing = _planner.Data.SavedConnections.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            _planner.Data.SavedConnections.Add(profile);
            SavedConnections.Add(profile);
        }
        else
        {
            existing.Server = profile.Server;
            existing.DatabaseName = profile.DatabaseName;
            existing.WindowsAuthentication = profile.WindowsAuthentication;
            existing.UserName = profile.UserName;
            existing.Password = profile.Password;
        }

        Database.ActiveConnectionName = name;
        Database.Provider = DatabaseProvider.SqlServerExpress;
        _selectedSavedConnection = existing ?? profile;
        Changed(nameof(SelectedSavedConnection));
        await _planner.SaveDatabaseSettingsAsync();
        UpdateDatabaseStatusLabel();
        DatabaseStatus = $"Профіль «{name}» збережено. " + DatabaseStatus;
        Changed(nameof(DatabaseStatus));
    }
    private async void ConnectEnsureSchema() => await RunDb(async () =>
    {
        if (Database.Provider != DatabaseProvider.SqlServerExpress)
            throw new InvalidOperationException("Оберіть «SQL Server Express» у полі «Сховище» перед підключенням.");

        var message = await _database.EnsureSchemaAsync(Database, _planner.Data);
        await _database.SaveDataAsync(Database, _planner.Data);
        await _planner.SaveDatabaseSettingsAsync();
        UpdateDatabaseStatusLabel();
        return message + " Дані синхронізовано з SQL.";
    });
    private void PickImage()
    {
        if (SelectedActivity is null) return;
        using var dialog = new System.Windows.Forms.OpenFileDialog
        {
            Filter = "Зображення|*.png;*.jpg;*.jpeg;*.webp;*.ico;*.bmp",
            Title = "Обрати іконку активності (рекомендовано 64×64 або 128×128)"
        };
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
        SelectedActivity.IconImagePath = ActivityIconService.ImportIcon(dialog.FileName);
        _planner.Data.CategoryIconPaths[SelectedActivity.Category] = SelectedActivity.IconImagePath;
        LoadImageIcons();
        SyncSelectedImageIcon();
        SaveCatalog();
        Changed(nameof(SelectedActivity));
    }
    private async void SaveApp()
    {
        await _planner.SaveDatabaseSettingsAsync();
        Changed(nameof(App));
    }

    private async void ResetProgress()
    {
        var anchor = PlannerService.DefaultProgressAnchorDate;
        var anchorLabel = anchor.ToString("dd.MM.yyyy");
        var confirm = System.Windows.MessageBox.Show(
            $"Скинути весь прогрес у плануванні, огляді, навчальних траєкторіях і довіднику активностей?\n\nТиждень почнеться заново з {anchorLabel}. Налаштування (AI, Obsidian, БД, іконки категорій) збережуться.",
            "Підтвердження скидання",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);
        if (confirm != System.Windows.MessageBoxResult.Yes)
            return;

        await _planner.ResetAllProgressAsync(anchor);
        IconSpriteService.EnsureCatalogActivities(_planner.Data);
        IconSpriteService.ApplyToCatalog(_planner.Data);
        _planner.Data.SchemaVersion = 7;
        await _planner.SaveActivityCatalogAsync();

        Catalog.Clear();
        foreach (var item in _planner.Data.ActivityCatalog.OrderBy(x => x.SortOrder))
            Catalog.Add(item);
        SelectedActivity = Catalog.FirstOrDefault();
        SyncSelectedImageIcon();
        RefreshActivityPlan();

        RefreshLearningPaths();
        SelectedPath = LearningPaths.FirstOrDefault();

        BuildWeekOptions(anchor);
        BuildWeekHeatmap();
        await LoadSelectedWeekAsync();

        ResetProgressStatus = $"Прогрес скинуто. Стартова дата: {anchorLabel}.";
        Changed(nameof(ResetProgressStatus));
    }

    private async void ExportGoogle()
    {
        try
        {
            GoogleCalendarStatus = "Експортується…";
            Changed(nameof(GoogleCalendarStatus));
            var week = SelectedWeek?.Start ?? _planner.Data.ActiveWeekStart;
            var file = await _googleCalendar.ExportWeekAsync(_planner.Data, week, App.GoogleCalendarFolder);
            GoogleCalendarStatus = "Експорт .ics: " + file + " — імпортуйте в Google Calendar.";
        }
        catch (Exception ex)
        {
            GoogleCalendarStatus = "Помилка: " + ex.Message;
        }
        Changed(nameof(GoogleCalendarStatus));
    }
    private async void ExportCurrentWeekToObsidian()
    {
        try
        {
            ObsidianStatus = "Експортується…";
            Changed(nameof(ObsidianStatus));
            var week = SelectedWeek?.Start ?? _planner.Data.ActiveWeekStart;
            var file = await _obsidian.ExportWeekAsync(_planner.Data, week, App.ObsidianVaultPath);
            ObsidianStatus = "Експорт завершено: " + file;
        }
        catch (Exception ex)
        {
            ObsidianStatus = "Помилка експорту: " + ex.Message;
        }
        Changed(nameof(ObsidianStatus));
    }
    private async void TestDb() => await RunDb(() => _database.TestAsync(Database));
    private async void CreateDb() => await RunDb(() => _database.CreateDatabaseAsync(Database));
    private async void CreateDbTables() => await RunDb(() => _database.CreateTablesAsync(Database));
    private async void Migrate() => await RunDb(() => _database.MigrateAsync(Database, _planner.Data));
    private async Task RunDb(Func<Task<string>> operation)
    {
        try
        {
            DatabaseStatus = "Виконується…";
            Changed(nameof(DatabaseStatus));
            DatabaseStatus = await operation();
        }
        catch (Exception ex)
        {
            DatabaseStatus = "Помилка: " + ex.Message;
        }

        Changed(nameof(DatabaseStatus));
    }

    private void ShowSqlWarningIfAny()
    {
        if (string.IsNullOrWhiteSpace(_store.LastSqlSyncWarning))
            return;

        DatabaseStatus = _store.LastSqlSyncWarning;
        Changed(nameof(DatabaseStatus));
    }

    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    private static DateOnly Monday(DateOnly date) => date.AddDays(-((int)date.DayOfWeek + 6) % 7);
}

public sealed class IconOptionVm
{
    public required string FileName { get; init; }
    public required string Label { get; init; }
    public System.Windows.Media.ImageSource? Preview { get; init; }
}

public sealed class WeekOption(DateOnly start)
{
    public DateOnly Start { get; } = start;
    public string Label => $"{Start:dd.MM.yyyy} — {Start.AddDays(6):dd.MM.yyyy}";
    public override string ToString() => Label;
}

public sealed class TaskItemVm : INotifyPropertyChanged
{
    private readonly Action<TaskItemVm> _toggled; private readonly Action<TaskItemVm> _saved; public PlanTask Model { get; }
    public TaskItemVm(PlanTask model, ActivityDefinition? activity, string? imagePath, Action<TaskItemVm> toggled, Action<TaskItemVm> saved)
    {
        Model = model; _toggled = toggled; _saved = saved;
        Icon = activity?.Icon ?? "•"; Color = activity?.Color ?? "#94A3B8"; ActivityName = activity?.Name ?? model.Area.ToString();
        DayStripeColor = DayStripeColorFor(model.Date.DayOfWeek);
        Date = model.Date.ToString("ddd dd.MM", new System.Globalization.CultureInfo("uk-UA"));
        IconImage = IconImageHelper.Load(imagePath, 32);
        HasIconImage = IconImage is not null;
        SaveTask = new RelayCommand(() => _saved(this));
    }
    public string Icon { get; } public string Color { get; } public string DayStripeColor { get; } public string ActivityName { get; }
    public System.Windows.Media.ImageSource? IconImage { get; }
    public bool HasIconImage { get; }
    public bool HasGlyphIcon => !HasIconImage; public string Title => Model.Title; public string Detail => Model.Detail; public string Time => Model.ScheduledTime; public string Duration => $"{Model.Minutes} хв"; public string Date { get; }
    public string GuideUrl => Model.GuideUrl;
    public bool HasGuideUrl => !string.IsNullOrWhiteSpace(Model.GuideUrl);
    public string TitleInput { get => Model.Title; set { Model.Title = value; Changed(); Changed(nameof(Title)); } } public string DescriptionInput { get => Model.Detail; set { Model.Detail = value; Changed(); Changed(nameof(Detail)); } } public string TimeInput { get => Model.ScheduledTime; set { Model.ScheduledTime = value; Changed(); Changed(nameof(Time)); } } public string DurationInput { get => Model.Minutes.ToString(); set { if (int.TryParse(value, out var minutes) && minutes > 0) Model.Minutes = minutes; Changed(); Changed(nameof(Duration)); } } public string GuideUrlInput { get => Model.GuideUrl; set { Model.GuideUrl = value; Changed(); } }
    public bool Done { get => Model.IsDone; set { if (Model.IsDone == value) return; Model.IsDone = value; Changed(); _toggled(this); } } public ICommand SaveTask { get; } public event PropertyChangedEventHandler? PropertyChanged; private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public static string DayStripeColorFor(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "#2563EB",
        DayOfWeek.Tuesday => "#16A34A",
        DayOfWeek.Wednesday => "#D97706",
        DayOfWeek.Thursday => "#9333EA",
        DayOfWeek.Friday => "#DC2626",
        DayOfWeek.Saturday => "#475569",
        _ => "#64748B"
    };
}

public sealed class PlannerDayGroupVm
{
    public PlannerDayGroupVm(DateOnly date, IReadOnlyList<TaskItemVm> tasks)
    {
        Date = date;
        DayStripeColor = TaskItemVm.DayStripeColorFor(date.DayOfWeek);
        Tasks = new ObservableCollection<TaskItemVm>(tasks);
    }

    public DateOnly Date { get; }
    public string DayStripeColor { get; }
    public ObservableCollection<TaskItemVm> Tasks { get; }
}
