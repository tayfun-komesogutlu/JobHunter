using System.Data;
using Dapper;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Entities;
using Microsoft.Data.Sqlite;

namespace JobHunter.Infrastructure.Persistence;

public class ProfileRepository : IProfileRepository
{
    private readonly string _connectionString;

    public ProfileRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private IDbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<Profile?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var row = await db.QueryFirstOrDefaultAsync<ProfileDbModel>(
            "SELECT * FROM Profiles WHERE Id = @Id;", new { Id = id });
        return row?.ToEntity();
    }

    public async Task<IEnumerable<Profile>> GetAllAsync(CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var rows = await db.QueryAsync<ProfileDbModel>("SELECT * FROM Profiles ORDER BY CreatedAt DESC;");
        return rows.Select(r => r.ToEntity());
    }

    public async Task<int> AddAsync(Profile profile, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var sql = @"
            INSERT INTO Profiles (Name, CvText, ExtractedKeywordsJson, CreatedAt)
            VALUES (@Name, @CvText, @ExtractedKeywordsJson, @CreatedAt);
            SELECT last_insert_rowid();
        ";
        var id = await db.ExecuteScalarAsync<int>(sql, new
        {
            profile.Name,
            profile.CvText,
            profile.ExtractedKeywordsJson,
            CreatedAt = profile.CreatedAt.ToString("O")
        });
        profile.Id = id;
        return id;
    }

    private class ProfileDbModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CvText { get; set; } = string.Empty;
        public string? ExtractedKeywordsJson { get; set; }
        public string CreatedAt { get; set; } = string.Empty;

        public Profile ToEntity() => new()
        {
            Id = Id,
            Name = Name,
            CvText = CvText,
            ExtractedKeywordsJson = ExtractedKeywordsJson,
            CreatedAt = DateTime.TryParse(CreatedAt, out var dt) ? dt : DateTime.UtcNow
        };
    }
}
