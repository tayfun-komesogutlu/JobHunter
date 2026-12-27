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
            INSERT INTO Profiles (Name, CvText, RawCvText, SearchTerms, AiSummary, SkillsJson, ExtractedKeywordsJson, CreatedAt)
            VALUES (@Name, @CvText, @RawCvText, @SearchTerms, @AiSummary, @SkillsJson, @ExtractedKeywordsJson, @CreatedAt);
            SELECT last_insert_rowid();
        ";
        var id = await db.ExecuteScalarAsync<int>(sql, new
        {
            profile.Name,
            profile.CvText,
            profile.RawCvText,
            profile.SearchTerms,
            profile.AiSummary,
            profile.SkillsJson,
            profile.ExtractedKeywordsJson,
            CreatedAt = profile.CreatedAt.ToString("O")
        });
        profile.Id = id;
        return id;
    }

    public async Task UpdateAsync(Profile profile, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var sql = @"
            UPDATE Profiles 
            SET Name = @Name, 
                CvText = @CvText, 
                RawCvText = @RawCvText, 
                SearchTerms = @SearchTerms, 
                AiSummary = @AiSummary, 
                SkillsJson = @SkillsJson, 
                ExtractedKeywordsJson = @ExtractedKeywordsJson
            WHERE Id = @Id;
        ";
        await db.ExecuteAsync(sql, new
        {
            profile.Id,
            profile.Name,
            profile.CvText,
            profile.RawCvText,
            profile.SearchTerms,
            profile.AiSummary,
            profile.SkillsJson,
            profile.ExtractedKeywordsJson
        });
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync("DELETE FROM Profiles WHERE Id = @Id;", new { Id = id });
    }

    private class ProfileDbModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CvText { get; set; } = string.Empty;
        public string RawCvText { get; set; } = string.Empty;
        public string SearchTerms { get; set; } = string.Empty;
        public string AiSummary { get; set; } = string.Empty;
        public string SkillsJson { get; set; } = "[]";
        public string? ExtractedKeywordsJson { get; set; }
        public string CreatedAt { get; set; } = string.Empty;

        public Profile ToEntity() => new()
        {
            Id = Id,
            Name = Name,
            CvText = CvText,
            RawCvText = RawCvText ?? string.Empty,
            SearchTerms = SearchTerms ?? string.Empty,
            AiSummary = AiSummary ?? string.Empty,
            SkillsJson = SkillsJson ?? "[]",
            ExtractedKeywordsJson = ExtractedKeywordsJson,
            CreatedAt = DateTime.TryParse(CreatedAt, out var dt) ? dt : DateTime.UtcNow
        };
    }
}
