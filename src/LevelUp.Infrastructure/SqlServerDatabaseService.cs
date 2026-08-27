using System.Text.Json;
using LevelUp.Domain;
using Microsoft.Data.SqlClient;

namespace LevelUp.Infrastructure;

public sealed class SqlServerDatabaseService
{
    public async Task<string> TestAsync(DatabaseSettings settings)
    {
        ValidateSettings(settings);

        await using (var master = new SqlConnection(ConnectionString(settings, useTargetDatabase: false)))
        {
            await OpenAsync(master, settings);
        }

        if (!await DatabaseExistsAsync(settings))
        {
            return $"Сервер «{settings.Server}» доступний. База «{settings.DatabaseName}» ще не існує — натисніть «Підключити і ініціалізувати».";
        }

        await using (var target = new SqlConnection(ConnectionString(settings, useTargetDatabase: true)))
        {
            await OpenAsync(target, settings);
            return $"Підключення успішне: {target.DataSource} / {target.Database}";
        }
    }

    public async Task<string> EnsureSchemaAsync(DatabaseSettings settings, LevelUpData? seedData = null)
    {
        ValidateSettings(settings);

        await using (var master = new SqlConnection(ConnectionString(settings, useTargetDatabase: false)))
        {
            await OpenAsync(master, settings);
            await using var command = new SqlCommand(
                $"IF DB_ID(N'{EscapeLiteral(settings.DatabaseName)}') IS NULL CREATE DATABASE {QuoteIdentifier(settings.DatabaseName)};",
                master);
            await command.ExecuteNonQueryAsync();
        }

        await CreateTablesAsync(settings);

        if (seedData is not null && !await HasDocumentAsync(settings))
            await WriteDocumentAsync(settings, seedData);

        await using (var verify = new SqlConnection(ConnectionString(settings, useTargetDatabase: true)))
        {
            await OpenAsync(verify, settings);
            return $"Підключено: {verify.DataSource} / {verify.Database}. Схема готова.";
        }
    }

    public async Task<string> CreateDatabaseAsync(DatabaseSettings settings)
    {
        ValidateSettings(settings);
        await using var connection = new SqlConnection(ConnectionString(settings, useTargetDatabase: false));
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            $"IF DB_ID(N'{EscapeLiteral(settings.DatabaseName)}') IS NULL CREATE DATABASE {QuoteIdentifier(settings.DatabaseName)};",
            connection);
        await command.ExecuteNonQueryAsync();
        return $"Базу даних {settings.DatabaseName} створено або вона вже існує.";
    }

    public async Task<string> CreateTablesAsync(DatabaseSettings settings)
    {
        ValidateSettings(settings);

        const string sql = """
            IF OBJECT_ID(N'dbo.AppDocuments', N'U') IS NULL
            CREATE TABLE dbo.AppDocuments (
              DocumentKey nvarchar(128) NOT NULL PRIMARY KEY,
              Json nvarchar(max) NOT NULL,
              UpdatedUtc datetime2 NOT NULL
            );

            IF OBJECT_ID(N'dbo.ActivityDefinitions', N'U') IS NULL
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
              IncludeInStatistics bit NOT NULL,
              IconImagePath nvarchar(500) NOT NULL CONSTRAINT DF_ActivityDefinitions_IconImagePath DEFAULT(''),
              ReminderMinutesBefore int NOT NULL CONSTRAINT DF_ActivityDefinitions_ReminderMinutesBefore DEFAULT(0)
            );

            IF OBJECT_ID(N'dbo.PlanTasks', N'U') IS NULL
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

            IF OBJECT_ID(N'dbo.LearningPaths', N'U') IS NULL
            CREATE TABLE dbo.LearningPaths (
              Id uniqueidentifier NOT NULL PRIMARY KEY,
              Name nvarchar(200) NOT NULL,
              Icon nvarchar(16) NOT NULL,
              Color nvarchar(20) NOT NULL
            );

            IF OBJECT_ID(N'dbo.LearningTopics', N'U') IS NULL
            CREATE TABLE dbo.LearningTopics (
              Id uniqueidentifier NOT NULL PRIMARY KEY,
              LearningPathId uniqueidentifier NOT NULL,
              Title nvarchar(300) NOT NULL,
              SortOrder int NOT NULL,
              IsCompleted bit NOT NULL,
              IsCurrent bit NOT NULL,
              CompletedOn date NULL,
              Notes nvarchar(1000) NOT NULL,
              CONSTRAINT FK_LearningTopics_Paths FOREIGN KEY (LearningPathId) REFERENCES dbo.LearningPaths(Id)
            );

            IF OBJECT_ID(N'dbo.Measurements', N'U') IS NULL
            CREATE TABLE dbo.Measurements (
              [Date] date NOT NULL PRIMARY KEY,
              WeightKg decimal(5,2) NOT NULL,
              HeightCm decimal(5,2) NOT NULL,
              PullUps int NOT NULL,
              PushUps int NOT NULL,
              PlankSeconds int NOT NULL
            );

            IF OBJECT_ID(N'dbo.ActivityLogs', N'U') IS NULL
            CREATE TABLE dbo.ActivityLogs (
              Id uniqueidentifier NOT NULL PRIMARY KEY,
              [Date] date NOT NULL,
              Area int NOT NULL,
              Minutes int NOT NULL,
              Note nvarchar(1000) NOT NULL
            );

            IF OBJECT_ID(N'dbo.Goals', N'U') IS NULL
            CREATE TABLE dbo.Goals (
              Name nvarchar(200) NOT NULL PRIMARY KEY,
              Target nvarchar(300) NOT NULL,
              Progress int NOT NULL,
              Accent nvarchar(20) NOT NULL
            );
            """;

        await using var connection = new SqlConnection(ConnectionString(settings, useTargetDatabase: true));
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
        await EnsureColumnMigrationsAsync(connection);
        return "Таблиці створено або вже існують.";
    }

    public async Task<string> MigrateAsync(DatabaseSettings settings, LevelUpData data)
    {
        await EnsureSchemaAsync(settings, null);
        await WriteDocumentAsync(settings, data);
        await SyncNormalizedTablesAsync(settings, data);
        return "Дані JSON перенесено до SQL Server. Таблиці синхронізовано.";
    }

    public async Task<LevelUpData?> LoadDataAsync(DatabaseSettings settings)
    {
        ValidateSettings(settings);
        if (!await DatabaseExistsAsync(settings) || !await HasDocumentAsync(settings))
            return null;

        const string sql = "SELECT Json FROM dbo.AppDocuments WHERE DocumentKey = @key";
        await using var connection = new SqlConnection(ConnectionString(settings, useTargetDatabase: true));
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@key", "levelup-data");
        var json = (string?)await command.ExecuteScalarAsync();
        if (string.IsNullOrWhiteSpace(json))
            return null;

        return JsonSerializer.Deserialize<LevelUpData>(json);
    }

    public async Task SaveDataAsync(DatabaseSettings settings, LevelUpData data)
    {
        ValidateSettings(settings);
        await EnsureSchemaAsync(settings, null);
        await WriteDocumentAsync(settings, data);
        await SyncNormalizedTablesAsync(settings, data);
    }

    private async Task SyncNormalizedTablesAsync(DatabaseSettings settings, LevelUpData data)
    {
        await using var connection = new SqlConnection(ConnectionString(settings, useTargetDatabase: true));
        await connection.OpenAsync();
        await using var tx = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            await ExecuteAsync(connection, tx, "DELETE FROM dbo.PlanTasks;");
            await ExecuteAsync(connection, tx, "DELETE FROM dbo.LearningTopics;");
            await ExecuteAsync(connection, tx, "DELETE FROM dbo.LearningPaths;");
            await ExecuteAsync(connection, tx, "DELETE FROM dbo.ActivityDefinitions;");

            foreach (var activity in data.ActivityCatalog)
            {
                const string insertActivity = """
                    INSERT INTO dbo.ActivityDefinitions
                    (Id, SortOrder, Name, Category, Icon, Color, Description, ProgressionType, DefaultDurationMinutes, TransferRule, IncludeInStatistics, IconImagePath, ReminderMinutesBefore)
                    VALUES (@Id, @SortOrder, @Name, @Category, @Icon, @Color, @Description, @ProgressionType, @DefaultDurationMinutes, @TransferRule, @IncludeInStatistics, @IconImagePath, @ReminderMinutesBefore);
                    """;
                await using var cmd = new SqlCommand(insertActivity, connection, tx);
                cmd.Parameters.AddWithValue("@Id", activity.Id);
                cmd.Parameters.AddWithValue("@SortOrder", activity.SortOrder);
                cmd.Parameters.AddWithValue("@Name", activity.Name);
                cmd.Parameters.AddWithValue("@Category", activity.Category);
                cmd.Parameters.AddWithValue("@Icon", activity.Icon);
                cmd.Parameters.AddWithValue("@Color", activity.Color);
                cmd.Parameters.AddWithValue("@Description", activity.Description);
                cmd.Parameters.AddWithValue("@ProgressionType", (int)activity.ProgressionType);
                cmd.Parameters.AddWithValue("@DefaultDurationMinutes", activity.DefaultDurationMinutes);
                cmd.Parameters.AddWithValue("@TransferRule", (int)activity.TransferRule);
                cmd.Parameters.AddWithValue("@IncludeInStatistics", activity.IncludeInStatistics);
                cmd.Parameters.AddWithValue("@IconImagePath", activity.IconImagePath ?? "");
                cmd.Parameters.AddWithValue("@ReminderMinutesBefore", activity.ReminderMinutesBefore);
                await cmd.ExecuteNonQueryAsync();
            }

            foreach (var task in data.Tasks)
            {
                const string insertTask = """
                    INSERT INTO dbo.PlanTasks
                    (Id, ActivityId, [Date], Title, Detail, Area, Minutes, ScheduledTime, GuideUrl, IsDone, IsReserve)
                    VALUES (@Id, @ActivityId, @Date, @Title, @Detail, @Area, @Minutes, @ScheduledTime, @GuideUrl, @IsDone, @IsReserve);
                    """;
                await using var cmd = new SqlCommand(insertTask, connection, tx);
                cmd.Parameters.AddWithValue("@Id", task.Id);
                cmd.Parameters.AddWithValue("@ActivityId", (object?)task.ActivityId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Date", task.Date.ToDateTime(TimeOnly.MinValue));
                cmd.Parameters.AddWithValue("@Title", task.Title);
                cmd.Parameters.AddWithValue("@Detail", task.Detail);
                cmd.Parameters.AddWithValue("@Area", (int)task.Area);
                cmd.Parameters.AddWithValue("@Minutes", task.Minutes);
                cmd.Parameters.AddWithValue("@ScheduledTime", task.ScheduledTime);
                cmd.Parameters.AddWithValue("@GuideUrl", task.GuideUrl);
                cmd.Parameters.AddWithValue("@IsDone", task.IsDone);
                cmd.Parameters.AddWithValue("@IsReserve", task.IsReserve);
                await cmd.ExecuteNonQueryAsync();
            }

            foreach (var path in data.LearningPaths)
            {
                const string insertPath = """
                    INSERT INTO dbo.LearningPaths (Id, Name, Icon, Color)
                    VALUES (@Id, @Name, @Icon, @Color);
                    """;
                await using var cmd = new SqlCommand(insertPath, connection, tx);
                cmd.Parameters.AddWithValue("@Id", path.Id);
                cmd.Parameters.AddWithValue("@Name", path.Name);
                cmd.Parameters.AddWithValue("@Icon", path.Icon);
                cmd.Parameters.AddWithValue("@Color", path.Color);
                await cmd.ExecuteNonQueryAsync();

                foreach (var topic in path.Topics)
                {
                    const string insertTopic = """
                        INSERT INTO dbo.LearningTopics
                        (Id, LearningPathId, Title, SortOrder, IsCompleted, IsCurrent, CompletedOn, Notes)
                        VALUES (@Id, @LearningPathId, @Title, @SortOrder, @IsCompleted, @IsCurrent, @CompletedOn, @Notes);
                        """;
                    await using var topicCmd = new SqlCommand(insertTopic, connection, tx);
                    topicCmd.Parameters.AddWithValue("@Id", topic.Id);
                    topicCmd.Parameters.AddWithValue("@LearningPathId", path.Id);
                    topicCmd.Parameters.AddWithValue("@Title", topic.Title);
                    topicCmd.Parameters.AddWithValue("@SortOrder", topic.SortOrder);
                    topicCmd.Parameters.AddWithValue("@IsCompleted", topic.IsCompleted);
                    topicCmd.Parameters.AddWithValue("@IsCurrent", topic.IsCurrent);
                    topicCmd.Parameters.AddWithValue("@CompletedOn", (object?)topic.CompletedOn?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value);
                    topicCmd.Parameters.AddWithValue("@Notes", topic.Notes);
                    await topicCmd.ExecuteNonQueryAsync();
                }
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction tx, string sql)
    {
        await using var command = new SqlCommand(sql, connection, tx);
        await command.ExecuteNonQueryAsync();
    }

    private async Task EnsureColumnMigrationsAsync(SqlConnection connection)
    {
        const string sql = """
            IF COL_LENGTH('dbo.ActivityDefinitions', 'IconImagePath') IS NULL
              ALTER TABLE dbo.ActivityDefinitions ADD IconImagePath nvarchar(500) NOT NULL CONSTRAINT DF_ActivityDefinitions_IconImagePath DEFAULT('');
            IF COL_LENGTH('dbo.ActivityDefinitions', 'ReminderMinutesBefore') IS NULL
              ALTER TABLE dbo.ActivityDefinitions ADD ReminderMinutesBefore int NOT NULL CONSTRAINT DF_ActivityDefinitions_ReminderMinutesBefore DEFAULT(0);
            """;
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task WriteDocumentAsync(DatabaseSettings settings, LevelUpData data)
    {
        const string sql = """
            MERGE dbo.AppDocuments AS target
            USING (SELECT @key AS DocumentKey, @json AS Json) AS source
            ON target.DocumentKey = source.DocumentKey
            WHEN MATCHED THEN UPDATE SET Json = source.Json, UpdatedUtc = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (DocumentKey, Json, UpdatedUtc)
            VALUES (source.DocumentKey, source.Json, SYSUTCDATETIME());
            """;

        await using var connection = new SqlConnection(ConnectionString(settings, useTargetDatabase: true));
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@key", "levelup-data");
        command.Parameters.AddWithValue("@json", JsonSerializer.Serialize(data));
        await command.ExecuteNonQueryAsync();
    }

    private async Task<bool> HasDocumentAsync(DatabaseSettings settings)
    {
        if (!await DatabaseExistsAsync(settings))
            return false;

        const string sql = "SELECT COUNT(1) FROM dbo.AppDocuments WHERE DocumentKey = @key";
        await using var connection = new SqlConnection(ConnectionString(settings, useTargetDatabase: true));
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@key", "levelup-data");
        var count = (int)(await command.ExecuteScalarAsync() ?? 0);
        return count > 0;
    }

    private async Task<bool> DatabaseExistsAsync(DatabaseSettings settings)
    {
        const string sql = "SELECT DB_ID(@name)";
        await using var connection = new SqlConnection(ConnectionString(settings, useTargetDatabase: false));
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@name", settings.DatabaseName);
        var result = await command.ExecuteScalarAsync();
        return result is not null and not DBNull;
    }

    private static void ValidateSettings(DatabaseSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Server))
            throw new InvalidOperationException("Вкажіть сервер SQL (інстанс).");

        if (string.IsNullOrWhiteSpace(settings.DatabaseName))
            throw new InvalidOperationException("Вкажіть назву бази даних.");

        if (!settings.WindowsAuthentication &&
            (string.IsNullOrWhiteSpace(settings.UserName) || string.IsNullOrWhiteSpace(settings.Password)))
        {
            throw new InvalidOperationException("Для SQL-автентифікації потрібні логін і пароль.");
        }
    }

    private static async Task OpenAsync(SqlConnection connection, DatabaseSettings settings)
    {
        try
        {
            await connection.OpenAsync();
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(
                $"Не вдалося підключитися до «{settings.Server}». " +
                "Error 26 означає, що інстанс SQL не знайдено на цьому ПК. " +
                "Спробуйте: (localdb)\\MSSQLLocalDB або .\\SQLEXPRESS — кнопка ↻ у налаштуваннях. " +
                "Переконайтесь, що SQL Server Express / LocalDB встановлено і служба запущена.",
                ex);
        }
    }

    private static string ConnectionString(DatabaseSettings settings, bool useTargetDatabase)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = settings.Server.Trim(),
            InitialCatalog = useTargetDatabase ? settings.DatabaseName.Trim() : "master",
            TrustServerCertificate = true,
            ConnectTimeout = 15,
            Encrypt = false
        };

        if (settings.WindowsAuthentication)
            builder.IntegratedSecurity = true;
        else
        {
            builder.UserID = settings.UserName;
            builder.Password = settings.Password;
        }

        return builder.ConnectionString;
    }

    private static string QuoteIdentifier(string value) =>
        "[" + value.Replace("]", "]]", StringComparison.Ordinal) + "]";

    private static string EscapeLiteral(string value) =>
        value.Replace("'", "''", StringComparison.Ordinal);
}
