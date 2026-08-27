using System.Text.Json;

using LevelUp.Core;

using LevelUp.Domain;



namespace LevelUp.Infrastructure;



/// <summary>

/// JSON is always the source of truth. SQL sync is optional when Provider=SqlServerExpress.

/// </summary>

public sealed class AdaptiveDataStore(string dataDirectory) : IDataStore

{

    private readonly JsonDataStore _json = new(dataDirectory);

    private readonly SqlServerDatabaseService _sql = new();



    public string? LastSqlSyncWarning { get; private set; }



    public async Task<LevelUpData> LoadAsync()

    {

        var jsonData = await _json.LoadAsync();

        if (jsonData.Database.Provider != DatabaseProvider.SqlServerExpress)

            return jsonData;



        try

        {

            var fromSql = await _sql.LoadDataAsync(jsonData.Database);

            if (fromSql is null)

                return jsonData;



            fromSql.Database = jsonData.Database;

            if (jsonData.SavedConnections.Count > 0)

                fromSql.SavedConnections = jsonData.SavedConnections;

            LastSqlSyncWarning = null;

            return fromSql;

        }

        catch (Exception ex)

        {

            LastSqlSyncWarning = "SQL недоступний, використовую локальний JSON: " + ex.Message;

            return jsonData;

        }

    }



    public async Task SaveAsync(LevelUpData data)

    {

        await _json.SaveAsync(data);



        if (data.Database.Provider != DatabaseProvider.SqlServerExpress)

        {

            LastSqlSyncWarning = null;

            return;

        }



        try

        {

            await _sql.SaveDataAsync(data.Database, data);

            LastSqlSyncWarning = null;

        }

        catch (Exception ex)

        {

            LastSqlSyncWarning = "JSON збережено. SQL-помилка: " + ex.Message;

        }

    }

}


