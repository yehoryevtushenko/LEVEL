# SQL Server Express: schema and migration

The application is offline-first: it saves to `%LOCALAPPDATA%\LevelUp\Data\levelup.json` by default.

When SQL Server is selected in **Settings**, use **Connect and create schema** to:

1. Create the database if missing
2. Create all tables if missing
3. Seed the JSON document into `AppDocuments` on first connect

Saved connection profiles are stored in `levelup.json` and restored on the next launch.

## Current schema (created automatically)

The blob table holds the full application state for compatibility with `JsonDataStore`:

```sql
CREATE TABLE dbo.AppDocuments (
  DocumentKey nvarchar(128) NOT NULL PRIMARY KEY,
  Json nvarchar(max) NOT NULL,
  UpdatedUtc datetime2 NOT NULL
);
```

Normalized tables mirror the domain model and are ready for a future `SqlServerDataStore`:

```sql
CREATE TABLE dbo.ActivityDefinitions (
  Id uniqueidentifier NOT NULL PRIMARY KEY,
  SortOrder int NOT NULL,
  Name nvarchar(200) NOT NULL,
  Category nvarchar(50) NOT NULL,
  Icon nvarchar(16) NOT NULL,
  Color nvarchar(20) NOT NULL,
  Description nvarchar(1000) NOT NULL,
  ProgressionType int NOT NULL,
  DefaultDurationMinutes int NOT NULL,
  TransferRule int NOT NULL,
  IncludeInStatistics bit NOT NULL
);

CREATE TABLE dbo.PlanTasks (
  Id uniqueidentifier NOT NULL PRIMARY KEY,
  ActivityId uniqueidentifier NULL,
  [Date] date NOT NULL,
  Title nvarchar(200) NOT NULL,
  Detail nvarchar(1000) NOT NULL,
  Area int NOT NULL,
  Minutes int NOT NULL,
  ScheduledTime nvarchar(10) NOT NULL,
  GuideUrl nvarchar(500) NOT NULL,
  IsDone bit NOT NULL,
  IsReserve bit NOT NULL
);

CREATE TABLE dbo.LearningPaths (
  Id uniqueidentifier NOT NULL PRIMARY KEY,
  Name nvarchar(200) NOT NULL,
  Icon nvarchar(16) NOT NULL,
  Color nvarchar(20) NOT NULL
);

CREATE TABLE dbo.LearningTopics (
  Id uniqueidentifier NOT NULL PRIMARY KEY,
  LearningPathId uniqueidentifier NOT NULL REFERENCES dbo.LearningPaths(Id),
  Title nvarchar(300) NOT NULL,
  SortOrder int NOT NULL,
  IsCompleted bit NOT NULL,
  IsCurrent bit NOT NULL,
  CompletedOn date NULL,
  Notes nvarchar(1000) NOT NULL
);
```

## Domain mapping

| Concept | Model | Table |
|---------|-------|-------|
| Activity directory (color, icon, transfer rules) | `ActivityDefinition` | `ActivityDefinitions` |
| Daily / weekly tasks | `PlanTask` | `PlanTasks` |
| Courses / trajectories | `LearningPath` + `LearningTopic` | `LearningPaths`, `LearningTopics` |

## Suggested connection string

`Server=(localdb)\MSSQLLocalDB;Database=LevelUpDB;Trusted_Connection=True;TrustServerCertificate=True`

## Next step

Implement `SqlServerDataStore` next to `JsonDataStore` using `Microsoft.Data.SqlClient`, keep `IDataStore` unchanged, and switch the active store when `Database.Provider = SqlServerExpress`.
