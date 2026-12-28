using System.Data;
using Dapper;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Entities;
using Microsoft.Data.Sqlite;

namespace JobHunter.Infrastructure.Persistence;

public class UkSponsorRepository : IUkSponsorRepository
{
    private readonly string _connectionString;

    public UkSponsorRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private IDbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<(IEnumerable<UkSponsor> Items, int TotalCount)> GetPagedAsync(string? search, string? townCity, string? route, int page, int pageSize, CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var whereClauses = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(search))
        {
            whereClauses.Add("(OrganisationName LIKE @Search OR NormalizedName LIKE @Search)");
            parameters.Add("@Search", $"%{search.Trim().ToLowerInvariant()}%");
        }

        if (!string.IsNullOrWhiteSpace(townCity))
        {
            whereClauses.Add("TownCity = @TownCity");
            parameters.Add("@TownCity", townCity);
        }

        if (!string.IsNullOrWhiteSpace(route))
        {
            whereClauses.Add("Route = @Route");
            parameters.Add("@Route", route);
        }

        var whereSql = whereClauses.Count > 0 ? "WHERE " + string.Join(" AND ", whereClauses) : string.Empty;

        var countSql = $"SELECT COUNT(1) FROM UkSponsors {whereSql};";
        var totalCount = await db.ExecuteScalarAsync<int>(countSql, parameters);

        var offset = (Math.Max(1, page) - 1) * pageSize;
        parameters.Add("@Limit", pageSize);
        parameters.Add("@Offset", offset);

        var dataSql = $@"
            SELECT Id, OrganisationName, NormalizedName, TownCity, County, TypeRating, Route, LastUpdatedUtc
            FROM UkSponsors
            {whereSql}
            ORDER BY OrganisationName ASC
            LIMIT @Limit OFFSET @Offset;
        ";

        var rows = await db.QueryAsync<UkSponsorDbModel>(dataSql, parameters);
        var items = rows.Select(r => r.ToEntity());

        return (items, totalCount);
    }

    public async Task<IEnumerable<string>> GetDistinctRoutesAsync(CancellationToken ct = default)
    {
        using var db = CreateConnection();
        return await db.QueryAsync<string>("SELECT DISTINCT Route FROM UkSponsors WHERE Route IS NOT NULL AND Route != '' ORDER BY Route;");
    }

    public async Task<IEnumerable<string>> GetDistinctCitiesAsync(CancellationToken ct = default)
    {
        using var db = CreateConnection();
        return await db.QueryAsync<string>("SELECT DISTINCT TownCity FROM UkSponsors WHERE TownCity IS NOT NULL AND TownCity != '' ORDER BY TownCity;");
    }

    public async Task<HashSet<string>> GetNormalizedSponsorSetAsync(CancellationToken ct = default)
    {
        using var db = CreateConnection();
        var names = await db.QueryAsync<string>("SELECT DISTINCT NormalizedName FROM UkSponsors WHERE NormalizedName IS NOT NULL AND NormalizedName != '';");
        return new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<string?> GetLastSyncTimeAsync(CancellationToken ct = default)
    {
        using var db = CreateConnection();
        return await db.ExecuteScalarAsync<string>("SELECT MAX(LastUpdatedUtc) FROM UkSponsors;");
    }

    public async Task<int> GetTotalCountAsync(CancellationToken ct = default)
    {
        using var db = CreateConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM UkSponsors;");
    }

    public async Task<int> UpsertBatchAsync(IEnumerable<UkSponsor> sponsors, CancellationToken ct = default)
    {
        using var db = (SqliteConnection)CreateConnection();
        await db.OpenAsync(ct);
        using var transaction = db.BeginTransaction();

        try
        {
            // Load existing keys (OrganisationName + "|" + TownCity + "|" + Route) to avoid duplicates efficiently
            var existingKeys = new HashSet<string>(
                await db.QueryAsync<string>("SELECT OrganisationName || '|' || COALESCE(TownCity, '') || '|' || COALESCE(Route, '') FROM UkSponsors;", transaction: transaction),
                StringComparer.OrdinalIgnoreCase
            );

            int addedCount = 0;
            var insertSql = @"
                INSERT INTO UkSponsors (OrganisationName, NormalizedName, TownCity, County, TypeRating, Route, LastUpdatedUtc)
                VALUES (@OrganisationName, @NormalizedName, @TownCity, @County, @TypeRating, @Route, @LastUpdatedUtc);
            ";

            foreach (var sponsor in sponsors)
            {
                var key = $"{sponsor.OrganisationName}|{sponsor.TownCity ?? string.Empty}|{sponsor.Route ?? string.Empty}";
                if (existingKeys.Add(key))
                {
                    await db.ExecuteAsync(insertSql, new
                    {
                        sponsor.OrganisationName,
                        sponsor.NormalizedName,
                        sponsor.TownCity,
                        sponsor.County,
                        sponsor.TypeRating,
                        sponsor.Route,
                        sponsor.LastUpdatedUtc
                    }, transaction);
                    addedCount++;
                }
            }

            transaction.Commit();
            return addedCount;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private class UkSponsorDbModel
    {
        public int Id { get; set; }
        public string OrganisationName { get; set; } = string.Empty;
        public string NormalizedName { get; set; } = string.Empty;
        public string? TownCity { get; set; }
        public string? County { get; set; }
        public string? TypeRating { get; set; }
        public string? Route { get; set; }
        public string LastUpdatedUtc { get; set; } = string.Empty;

        public UkSponsor ToEntity() => new()
        {
            Id = Id,
            OrganisationName = OrganisationName,
            NormalizedName = NormalizedName,
            TownCity = TownCity,
            County = County,
            TypeRating = TypeRating,
            Route = Route,
            LastUpdatedUtc = LastUpdatedUtc
        };
    }
}
