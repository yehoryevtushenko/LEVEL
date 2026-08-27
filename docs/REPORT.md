# Level Up — звіт про розробку

## Постановка задачі

**Level Up** — персональний десктопний планувальник розвитку для підлітка на період **двох років**. Застосунок допомагає планувати щоденні активності (здоров'я, сила, навчання, програмування, музика, велосипед, відновлення), відстежувати прогрес, будувати навчальні траєкторії та інтегруватися з зовнішніми інструментами (Obsidian, Google Calendar).

### Технічний стек і архітектура

- **Платформа:** WPF, патерн **MVVM**, **.NET 8+** (UI — `net9.0-windows`, Core/Domain/Infrastructure — `net9.0`)
- **Рішення:** `LevelUp.sln` з чотирма проєктами:
  - **LevelUp.Domain** — моделі даних, enum-и, `LevelUpData`
  - **LevelUp.Core** — бізнес-логіка планувальника (`PlannerService`, `IPlannerService`, `IDataStore`, дефолтні активності, міграції схеми JSON)
  - **LevelUp.Infrastructure** — збереження (JSON, SQL Server), експорт, іконки, AI-контекст
  - **LevelUp.UI** — WPF-інтерфейс, ViewModel-и, UserControl-и для Visual Studio Designer

### Сценарії використання

1. **Огляд (Dashboard)** — відсоток виконання поточного тижня, список завдань на сьогодні з іконками та гіперпосиланнями
2. **Планування (Planner)** — тижневий план з навігацією по місяцях/тижнях, heatmap 104 тижні, редагування рядків завдань inline
3. **Довідник активностей (Catalog)** — CRUD активностей, іконки NeonGlow, нагадування, правила перенесення
4. **Навчальні траєкторії (Learning)** — напрями з темами, корзина, AI-контекст для генерації планів
5. **Налаштування (Settings)** — іконки, AI, Obsidian, Google Calendar (.ics), трей/сповіщення, база даних, скидання прогресу

### Вимоги до збереження даних

- **JSON за замовчуванням** — offline-first, `%LOCALAPPDATA%\LevelUp\Data\levelup.json` з атомарним записом (`.tmp` + backup `.bak`)
- **SQL Server Express (опційно)** — `AdaptiveDataStore`: JSON завжди source of truth; при `Provider=SqlServerExpress` — синхронізація з SQL з graceful fallback при недоступності сервера
- Документація схеми: `docs/SQL_SERVER_SETUP.md`

### Інтеграції

- **Obsidian** — експорт обраного тижня у Markdown з front matter і чеклістами
- **Google Calendar** — експорт `.ics` для імпорту в календар
- **Системний трей** — згортання при закритті (опційно), контекстне меню «Відкрити / Вихід»
- **Сповіщення** — нагадування за N хвилин до активності, toast і modal alert з мотиваційними цитатами

### Іконки

- Набір **NeonGlow** зі sprite-sheet `icons.png` (5×2 сітка), вбудований у збірку (`pack://application`)
- Користувацькі PNG/JPG у `%LOCALAPPDATA%\LevelUp\Icons`
- Призначення іконок категоріям у Settings і Catalog

### UI / Visual Studio Designer

- Кожен основний екран — окремий **UserControl** (`DashboardView`, `PlannerView`, `CatalogView`, `LearningView`, `SettingsView`, `PlannerTaskRowView`, `WeekHeatmapView`)
- Design-time дані: `PlannerDesignContext`, `PlannerTaskDesignItem` для попереднього перегляду в VS XAML Designer
- `MarkupCompilePass1DependsOn` для коректної компіляції XAML у DesignTimeBuild

### Git / GitHub

- Репозиторій на GitHub: `https://github.com/yehoryevtushenko/LEVEL.git`
- `.gitignore` для build artifacts, `.vs/`, secrets, temp images
- Гілка роботи: `LevelUp-icon-settings-update`

---

## Внесені зміни

### UI / Visual Studio Designer

- **MainWindow shell** — кастомне безрамкове вікно (`WindowStyle=None`) з боковою панеллю навігації, drag-region, кнопками згорнути/розгорнути/трей/закрити; `WindowChrome` + `WndProc` для resize по краях
- **MainWindow layout** — двоколонкова сітка: sidebar (205px) + content area з page header (title, month nav, week nav, heatmap) і content views grid
- **DashboardView** — картка «Цього тижня» з ProgressBar, список сьогоднішніх завдань з PNG/glyph іконками, описом і Hyperlink на guide URL
- **PlannerView** — групування завдань по днях з кольоровою смугою (`DayStripeColor`), вкладені `PlannerTaskRowView` через ItemsControl
- **PlannerTaskRowView** — компактний рядок (42px): іконка (Image або Segoe Fluent glyph), Save + Done, дата/активність, time/duration, title/guide/description; design-time `d:DataContext` з `PlannerTaskDesignItem`
- **WeekHeatmapView** — 104 клітинки (4 ряди × UniformGrid), колір за % виконання, клік для вибору тижня, outline для selected
- **WeekHeatmapPalette** — інтерполяція червоний → жовтий → зелений (0–100%), сірий для майбутніх тижнів
- **CatalogView** — master-detail: список активностей + форма властивостей з ComboBox іконок і імпортом PNG
- **LearningView** — створення напрямів, список тем, корзина з restore/permanent delete, AI-контекст
- **SettingsView** — секції: скидання прогресу, іконки NeonGlow, AI, Obsidian, Google Calendar, сповіщення/трей, база даних
- **AppResources.xaml** — темна палітра (PageBrush, PanelBrush, MintBrush), стилі Nav/NavWindow, IconImageComboBox, IconOptionItemTemplate, HexBrushConverter, BoolToVisibility
- **Design/** — `PlannerDesignContext`, `PlannerDayDesignGroup`, `PlannerTaskDesignItem` для VS Designer preview
- **MainViewModel** — центральний VM: навігація, week/month heatmap (104 тижні), Catalog/Learning/Settings commands, IconOptionVm, TaskItemVm, PlannerDayGroupVm, WeekHeatmapCellVm
- **TaskItemVm** — binding для PlannerTaskRowView: IconImage через `IconImageHelper`, DayStripeColor за днем тижня, inline edit полів
- **ToastNotificationWindow / AlertWindow** — спливаючі нагадування та modal alert при настанні часу активності
- **HideLegacyColorEditor** — приховування застарілого поля «Колір (HEX)» у візуальному дереві

### Domain

- **LevelUpData** — `SchemaVersion` (поточна v6), Tasks, ActivityCatalog, LearningPaths, Database, SavedConnections, CategoryIconPaths, Motivations, App settings
- **ActivityDefinition** — Icon, Color, IconImagePath, ReminderMinutesBefore, ProgressionType, TransferRule, IncludeInStatistics
- **PlanTask** — ActivityId, Date, Title, Detail, Area, Minutes, ScheduledTime, GuideUrl, IsDone, IsReserve
- **LearningPath / LearningTopic** — напрями з темами, IsDeleted/DeletedAt для soft delete, CompletionPercent
- **DatabaseSettings / SavedConnectionProfile** — Provider (Json | SqlServerExpress), Server, DatabaseName, Windows auth
- **AppSettings** — MinimizeToTray, EnableNotifications, ObsidianVaultPath, GoogleCalendarFolder, AI keys/prompts
- **MotivationQuote** — категорійні мотиваційні фрази для сповіщень
- **Enums** — Area, ProgressionType, TransferRule, DatabaseProvider

### Database

- **JsonDataStore** — load/save з seed-даними (Goals, Measurements), atomic write через `.tmp` + `.bak`
- **AdaptiveDataStore** — implements `IDataStore`; JSON завжди primary; SQL load/save при SqlServerExpress; `LastSqlSyncWarning` при fallback
- **SqlServerDatabaseService** — TestAsync, EnsureSchemaAsync (CREATE DATABASE + tables), CreateTablesAsync, MigrateAsync, LoadDataAsync/SaveDataAsync
- **SqlInstanceDiscoveryService** — автопошук інстансів: LocalDB, SQLEXPRESS, registry, SqlLocalDB.exe
- **Нормалізовані таблиці** — AppDocuments (blob JSON), ActivityDefinitions, PlanTasks, LearningPaths, LearningTopics (документовано в SQL_SERVER_SETUP.md)
- **MainViewModel DB UI** — ConnectAndEnsureSchema, SaveConnectionProfile, TestDatabase, MigrateJson, RefreshSqlInstances

### Icons

- **icons.png** — sprite-sheet як WPF Resource у LevelUp.UI.csproj (`Link="icons.png"`)
- **IconSpriteService** — каталог 10 іконок (Health, Strength, Bike, Music, Programming, Recovery, Study, German, Ukrainian, Gaming), SliceSprite для build tool, ApplyToCatalog для міграції
- **IconGridCropper** — 5×2 сітка, центрований square crop, OutputSize 128px
- **BundledIconCache** — lazy slice sprite в пам'ять один раз, dictionary fileName → ImageSource (Frozen)
- **ActivityIconService** — ListBundledIconFiles, IsBundledIcon, ImportIcon → UserIconsDirectory, ResolveUserIconPath, CategoryIconPath
- **IconImageHelper** — Load(): bundled через BundledIconCache, user icons з диска, scale до потрібного розміру
- **IconOptionVm + IconImageComboBox** — preview 24×48px у ComboBox у Catalog і Settings
- **Schema migration v6** — `IconSpriteService.ApplyToCatalog` при InitializeAsync
- **tools/SliceIcons** — CLI для нарізки sprite → окремі PNG при збірці/розробці

### Integrations

- **ObsidianExporter** — Markdown з YAML front matter, заголовки по днях, чеклісти `[ ]`/`[x]`, tags, guide links; default vault `%USERPROFILE%\Documents\Obsidian\Level Up`
- **GoogleCalendarExporter** — RFC5545 `.ics`, VEVENT per task, DTSTART/DTEND, escape, STATUS:COMPLETED; default folder `%USERPROFILE%\Documents\LevelUp\Calendar`
- **TrayService** — NotifyIcon, HideToTray з balloon tip, HandleClosing з MinimizeToTray, context menu
- **NotificationScheduler** — DispatcherTimer 30s, reminder toast за ReminderMinutesBefore, alert dialog при настанні часу, мотиваційні цитати з Motivations
- **LearningPlanContextBuilder** — формування контексту (пройдені/поточні/майбутні теми) для AI prompts
- **PlannerService seed week** — автогенерація типового тижня (вода, SQL/C#, навчання, велосипед, сила, гітара, резервний блок) з NHS guide URLs

### Git / DevOps

- **Initial commit** — LevelUp WPF planner solution (Domain/Core/Infrastructure/UI)
- **Remote origin** — `https://github.com/yehoryevtushenko/LEVEL.git`
- **`.gitignore`** — bin/obj, .vs, NuGet packages, .env/secrets, temp UUID png files (keep icons.png, Neo.ico)
- **`docs/SQL_SERVER_SETUP.md`** — схема SQL, domain mapping, connection string, migration path
- **README.md** — опис проєкту, offline-first JSON, посилання на SQL setup
- **UserSecretsId** у LevelUp.UI.csproj для локальних secrets (AI keys)
- **Гілка `LevelUp-icon-settings-update`** — робоча копія з оновленнями іконок і налаштувань (локально на `H:\ProjectNEO\`)
