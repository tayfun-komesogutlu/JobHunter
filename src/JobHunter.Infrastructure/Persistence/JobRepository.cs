using System.Data;
using Dapper;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Entities;
using JobHunter.Domain.Enums;
using Microsoft.Data.Sqlite;

namespace JobHunter.Infrastructure.Persistence;

public class JobRepository : IJobRepository
{
    private readonly string _connectionString;

    public JobRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private IDbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<bool> ExistsByExternalUrlAsync(string externalUrl, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var count = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM Jobs WHERE ExternalUrl = @ExternalUrl;",
            new { ExternalUrl = externalUrl });
        return count > 0;
    }

    public async Task<bool> ExistsByContentHashAsync(string contentHash, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var count = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM Jobs WHERE ContentHash = @ContentHash;",
            new { ContentHash = contentHash });
        return count > 0;
    }

    public async Task<int> AddAsync(Job job, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var sql = @"
            INSERT INTO Jobs (Source, ExternalUrl, ContentHash, Title, Company, Location, WorkModel, ContactInfo, MatchScore, MatchReason, Status, CreatedAt, UpdatedAt)
            VALUES (@Source, @ExternalUrl, @ContentHash, @Title, @Company, @Location, @WorkModel, @ContactInfo, @MatchScore, @MatchReason, @Status, @CreatedAt, @UpdatedAt);
            SELECT last_insert_rowid();
        ";
        var id = await db.ExecuteScalarAsync<int>(sql, new
        {
            Source = (int)job.Source,
            job.ExternalUrl,
            job.ContentHash,
            job.Title,
            job.Company,
            job.Location,
            WorkModel = (int)job.WorkModel,
            job.ContactInfo,
            job.MatchScore,
            job.MatchReason,
            Status = (int)job.Status,
            CreatedAt = job.CreatedAt.ToString("O"),
            UpdatedAt = job.UpdatedAt.ToString("O")
        });
        job.Id = id;
        return id;
    }

    public async Task<Job?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var row = await db.QueryFirstOrDefaultAsync<JobDbModel>(
            "SELECT * FROM Jobs WHERE Id = @Id;", new { Id = id });
        return row?.ToEntity();
    }

    public async Task<IEnumerable<Job>> GetAllAsync(CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var rows = await db.QueryAsync<JobDbModel>("SELECT * FROM Jobs ORDER BY MatchScore DESC, CreatedAt DESC;");
        return rows.Select(r => r.ToEntity());
    }

    public async Task<IEnumerable<Job>> GetByStatusAsync(JobStatus status, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var rows = await db.QueryAsync<JobDbModel>(
            "SELECT * FROM Jobs WHERE Status = @Status ORDER BY MatchScore DESC, CreatedAt DESC;",
            new { Status = (int)status });
        return rows.Select(r => r.ToEntity());
    }

    public async Task<IEnumerable<string>> GetHandledUrlsAsync(CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var urls = await db.QueryAsync<string>(
            "SELECT ExternalUrl FROM Jobs WHERE Status = @Applied OR Status = @Skipped;",
            new { Applied = (int)JobStatus.Applied, Skipped = (int)JobStatus.Skipped });
        return urls;
    }

    public async Task UpdateStatusAsync(int id, JobStatus status, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            "UPDATE Jobs SET Status = @Status, UpdatedAt = @UpdatedAt WHERE Id = @Id;",
            new { Id = id, Status = (int)status, UpdatedAt = DateTime.UtcNow.ToString("O") });
    }

    private class JobDbModel
    {
        public int Id { get; set; }
        public int Source { get; set; }
        public string ExternalUrl { get; set; } = string.Empty;
        public string ContentHash { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Company { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int WorkModel { get; set; }
        public string? ContactInfo { get; set; }
        public int MatchScore { get; set; }
        public string? MatchReason { get; set; }
        public int Status { get; set; }
        public string CreatedAt { get; set; } = string.Empty;
        public string UpdatedAt { get; set; } = string.Empty;

        public Job ToEntity() => new()
        {
            Id = Id,
            Source = (JobSource)Source,
            ExternalUrl = ExternalUrl,
            ContentHash = ContentHash,
            Title = Title,
            Company = Company,
            Location = Location,
            WorkModel = (WorkModel)WorkModel,
            ContactInfo = ContactInfo,
            MatchScore = MatchScore,
            MatchReason = MatchReason,
            Status = (JobStatus)Status,
            CreatedAt = DateTime.TryParse(CreatedAt, out var dtC) ? dtC : DateTime.UtcNow,
            UpdatedAt = DateTime.TryParse(UpdatedAt, out var dtU) ? dtU : DateTime.UtcNow
        };
    }
}
