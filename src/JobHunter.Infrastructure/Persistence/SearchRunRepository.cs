using System.Data;
using Dapper;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Entities;
using Microsoft.Data.Sqlite;

namespace JobHunter.Infrastructure.Persistence;

public class SearchRunRepository : ISearchRunRepository
{
    private readonly string _connectionString;

    public SearchRunRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private IDbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<int> AddAsync(SearchRun searchRun, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var sql = @"
            INSERT INTO SearchRuns (ProfileId, SelectedLocation, WorkModelsJson, RequestedCount, NewJobsFound, RunAt)
            VALUES (@ProfileId, @SelectedLocation, @WorkModelsJson, @RequestedCount, @NewJobsFound, @RunAt);
            SELECT last_insert_rowid();
        ";
        var id = await db.ExecuteScalarAsync<int>(sql, new
        {
            searchRun.ProfileId,
            searchRun.SelectedLocation,
            searchRun.WorkModelsJson,
            searchRun.RequestedCount,
            searchRun.NewJobsFound,
            RunAt = searchRun.RunAt.ToString("O")
        });
        searchRun.Id = id;
        return id;
    }

    public async Task<IEnumerable<SearchRun>> GetRecentAsync(int limit = 10, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var rows = await db.QueryAsync<SearchRunDbModel>(
            "SELECT * FROM SearchRuns ORDER BY RunAt DESC LIMIT @Limit;", new { Limit = limit });
        return rows.Select(r => r.ToEntity());
    }

    private class SearchRunDbModel
    {
        public int Id { get; set; }
        public int ProfileId { get; set; }
        public string SelectedLocation { get; set; } = string.Empty;
        public string WorkModelsJson { get; set; } = string.Empty;
        public int RequestedCount { get; set; }
        public int NewJobsFound { get; set; }
        public string RunAt { get; set; } = string.Empty;

        public SearchRun ToEntity() => new()
        {
            Id = Id,
            ProfileId = ProfileId,
            SelectedLocation = SelectedLocation,
            WorkModelsJson = WorkModelsJson,
            RequestedCount = RequestedCount,
            NewJobsFound = NewJobsFound,
            RunAt = DateTime.TryParse(RunAt, out var dt) ? dt : DateTime.UtcNow
        };
    }
}
