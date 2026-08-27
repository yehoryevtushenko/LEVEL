# Level Up — звіт про розробку

## Постановка задачі

**Level Up** — персональний десктопний планувальник розвитку на горизонт **двох років** (104 тижні). Продукт допомагає школяру з реалістичним навантаженням скласти детальні плани навчання та розвитку за напрямами, інтегрувати їх у щоденний графік, відстежувати виконання та експортувати розклад у зовнішні інструменти (Obsidian, Google Calendar).

### Контекст користувача

Цільовий користувач — **школяр, який одночасно навчається в двох школах**: українській та німецькій. Час обмежений; навантаження включає обидві навчальні програми, домашні завдання, підготовку до контрольних, а також інші активності (здоров'я, спорт, програмування, музика тощо). Застосунок має будувати **реалістичний графік**, який враховує фактичне навантаження двох шкіл і не допускає перевантаження.

У коді це відображено через окремі іконки та категорії **Ukrainian** / **German**, навчальний блок «Математика / німецька» у типовому тижні (`PlannerService`), резервний блок для перенесених завдань і heatmap на **104 тижні** — повний двохрічний горизонт планування.

### Вхідні дані

Користувач задає умови, на основі яких система формує план:

| Джерело | Що вводиться |
|--------|----------------|
| **Напрями розвитку (Learning)** | Для кожного напряму — **назва**, **мета** (`Goal`), **поточний рівень** (`Level`); теми додаються вручну або генеруються через AI |
| **Довідник активностей (Catalog)** | Існуючі активності: тривалість, розклад по днях, правила перенесення, нагадування |
| **Планувальник (Planner)** | Конкретні завдання на тиждень: дата, час, тривалість, опис |
| **Налаштування (Settings)** | Доступний час (неявно — через розклад активностей), обмеження, параметри AI (API key, model, base URL, system/user prompt templates) |

**Фіксовані параметри контексту:** доступний час доби, шкільне навантаження (дві школи), існуючі активності з каталогу, правила перенесення (`TransferRule`) та обмеження користувача.

**Цілі по темах** фіксуються на рівні кожного напряму (`LearningPath.Goal`) і мають бути **розписані на 2 роки** — через список тем (`LearningTopic`) з позначенням пройдених, поточної та майбутніх.

### Напрями розвитку

Система веде **напрями розвитку** — це не просто список завдань, а структуровані траєкторії (`LearningPath` + `LearningTopic`):

- За кожним напрямом, згідно з метою користувача, формується **план навчання і розвитку** — набір тем із порядком, статусом виконання (`IsCompleted`, `IsCurrent`) та нотатками.
- План має бути складений на рівні **світового фахівця (ultra expert)**: детальний, базований на дослідженнях, аналізі, сучасних тенденціях і усталених практиках. Це очікувана якість AI-генерації, а не ручного заповнення.
- Мета **зафіксована по кожному напряму** (`Goal`) і **розписана на 2 роки** через теми з `SortOrder`, прогресом (`CompletionPercent`) та soft delete (корзина).

Приклади напрямів у контексті користувача: програмування (SQL/C#), математика, німецька мова, фізичний розвиток, музика.

### AI-логіка (ключова частина продукту)

AI — центральний механізм формування планів розвитку:

1. **Користувач вводить мету** по кожному напряму (`NewPathGoal` → `LearningPath.Goal`).
2. **Програма сама формує промпт** на основі цілей і контексту:
   - `LearningPlanContextBuilder` (LevelUp.Core) збирає контекст: назва напряму, ціль, рівень, пройдені / поточна / майбутні теми;
   - результат доступний у UI як `SelectedPathContext` (екран Learning) — готовий текст для AI;
   - шаблони промптів зберігаються в `AppSettings`: `LearningPlanSystemPrompt`, `LearningPlanUserPromptTemplate`; параметри підключення — `AiApiKey`, `AiModel`, `AiBaseUrl`.
3. **За допомогою AI** (зовнішній LLM API) складається детальний план розвитку — перелік тем, послідовність, рекомендації на 2 роки.
4. **План інтегрується у графік повного часу** згідно реального навантаження:
   - `PlannerService` генерує тижневий розклад з урахуванням активностей (навчання, програмування, спорт, відновлення, резерв);
   - `PlanForActivity` будує розклад активності на **до 104 тижнів** вперед;
   - heatmap 104 тижнів відображає виконання по всьому двохрічному горизонту.

*Поточний стан реалізації:* інфраструктура AI (налаштування, формування контексту, шаблони промптів, збереження ключів через User Secrets) реалізована; прямий виклик LLM API для автоматичного наповнення тем — наступний крок розробки.

### Сценарії використання

1. **Огляд (Dashboard)** — відсоток виконання поточного тижня, список завдань на сьогодні з іконками та гіперпосиланнями
2. **Планування (Planner)** — тижневий план з навігацією по місяцях/тижнях, heatmap 104 тижні, редагування рядків завдань inline
3. **Довідник активностей (Catalog)** — CRUD активностей, іконки NeonGlow, нагадування, правила перенесення
4. **Навчальні траєкторії (Learning)** — створення напрямів з метою та рівнем, теми, корзина, **AI-контекст** для генерації планів
5. **Налаштування (Settings)** — іконки, **AI** (ключ, модель, промпти), Obsidian, Google Calendar (.ics), трей/сповіщення, база даних, скидання прогресу

### Технічна частина (підтримуюча інфраструктура)

Реалізація не замінює бізнес-логіку, а забезпечує її роботу:

- **Платформа:** WPF, патерн **MVVM**, **.NET 9** (`src/LevelUp.UI` — `net9.0-windows`; Domain/Core/Infrastructure — `net9.0`)
- **Архітектура:** `LevelUp.sln` — Domain (моделі), Core (`PlannerService`, `LearningPlanContextBuilder`), Infrastructure (JSON/SQL, експорт, іконки), UI (ViewModel-и, Views)
- **Збереження:** JSON offline-first (`%LOCALAPPDATA%\LevelUp\Data\levelup.json`); опційно SQL Server Express через `AdaptiveDataStore`
- **Інтеграції:** Obsidian (Markdown), Google Calendar (.ics), системний трей, сповіщення
- **Репозиторій:** `https://github.com/yehoryevtushenko/LEVEL.git`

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
- **LearningView** — створення напрямів (назва, мета, рівень), список тем, корзина з restore/permanent delete, відображення AI-контексту (`SelectedPathContext`)
- **SettingsView** — секції: скидання прогресу, іконки NeonGlow, AI (API key, model, base URL, system/user prompt templates), Obsidian, Google Calendar, сповіщення/трей, база даних
- **AppResources.xaml** — темна палітра (PageBrush, PanelBrush, MintBrush), стилі Nav/NavWindow, IconImageComboBox, IconOptionItemTemplate, HexBrushConverter, BoolToVisibility
- **Design/** — `PlannerDesignContext`, `PlannerDayDesignGroup`, `PlannerTaskDesignItem` для VS Designer preview
- **MainViewModel** — центральний VM: навігація, week/month heatmap (104 тижні), Catalog/Learning/Settings commands, `NewPathGoal`/`NewPathLevel`, `SelectedPathContext`, `SaveAiSettings`, IconOptionVm, TaskItemVm, PlannerDayGroupVm, WeekHeatmapCellVm
- **TaskItemVm** — binding для PlannerTaskRowView: IconImage через `IconImageHelper`, DayStripeColor за днем тижня, inline edit полів
- **ToastNotificationWindow / AlertWindow** — спливаючі нагадування та modal alert при настанні часу активності
- **HideLegacyColorEditor** — приховування застарілого поля «Колір (HEX)» у візуальному дереві

### Domain

- **LevelUpData** — `SchemaVersion` (поточна v6), Tasks, ActivityCatalog, LearningPaths, Database, SavedConnections, CategoryIconPaths, Motivations, App settings
- **ActivityDefinition** — Icon, Color, IconImagePath, ReminderMinutesBefore, ProgressionType, TransferRule, IncludeInStatistics
- **PlanTask** — ActivityId, Date, Title, Detail, Area, Minutes, ScheduledTime, GuideUrl, IsDone, IsReserve
- **LearningPath / LearningTopic** — напрями з метою (`Goal`), рівнем (`Level`), темами, IsDeleted/DeletedAt для soft delete, CompletionPercent
- **DatabaseSettings / SavedConnectionProfile** — Provider (Json | SqlServerExpress), Server, DatabaseName, Windows auth
- **AppSettings** — MinimizeToTray, EnableNotifications, ObsidianVaultPath, GoogleCalendarFolder, `AiApiKey`, `AiModel`, `AiBaseUrl`, `LearningPlanSystemPrompt`, `LearningPlanUserPromptTemplate`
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
- **IconSpriteService** — каталог 10 іконок (Health, Strength, Bike, Music, Programming, Recovery, Study, **German**, **Ukrainian**, Gaming), SliceSprite для build tool, ApplyToCatalog для міграції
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
- **LearningPlanContextBuilder** (LevelUp.Core) — автоматичне формування AI-контексту з мети, рівня та стану тем (пройдені / поточна / майбутні) для промптів генерації плану
- **PlannerService seed week** — автогенерація типового тижня (вода, SQL/C#, математика/німецька, велосипед, сила, гітара, резервний блок) з NHS guide URLs; `PlanForActivity` — розклад активності на до 104 тижнів

### Git / DevOps

- **Initial commit** — LevelUp WPF planner solution (Domain/Core/Infrastructure/UI)
- **Remote origin** — `https://github.com/yehoryevtushenko/LEVEL.git`
- **`.gitignore`** — bin/obj, .vs, NuGet packages, .env/secrets, temp UUID png files (keep icons.png, Neo.ico)
- **`docs/SQL_SERVER_SETUP.md`** — схема SQL, domain mapping, connection string, migration path
- **README.md** — опис проєкту, offline-first JSON, посилання на SQL setup
- **UserSecretsId** у LevelUp.UI.csproj для локальних secrets (AI keys)
- **Гілка `LevelUp-icon-settings-update`** — робоча копія з оновленнями іконок і налаштувань (локально на `H:\ProjectNEO\`)
