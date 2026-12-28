using Microsoft.Data.Sqlite;
using Dapper;

namespace JobHunter.Infrastructure.Persistence;

public class DbInitializer
{
    private readonly string _connectionString;

    public DbInitializer(string connectionString)
    {
        _connectionString = connectionString;
    }

    public void Initialize()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        // Create Profiles table
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS Profiles (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                CvText TEXT NOT NULL,
                RawCvText TEXT,
                SearchTerms TEXT,
                AiSummary TEXT,
                SkillsJson TEXT,
                ExtractedKeywordsJson TEXT,
                CreatedAt TEXT NOT NULL
            );
        ");

        // Ensure columns exist if table was created previously without them
        var tableInfo = connection.QueryAsync<ColumnInfo>("PRAGMA table_info(Profiles);").Result.ToList();
        if (!tableInfo.Any(c => c.Name.Equals("RawCvText", StringComparison.OrdinalIgnoreCase)))
        {
            connection.Execute("ALTER TABLE Profiles ADD COLUMN RawCvText TEXT;");
        }
        if (!tableInfo.Any(c => c.Name.Equals("SearchTerms", StringComparison.OrdinalIgnoreCase)))
        {
            connection.Execute("ALTER TABLE Profiles ADD COLUMN SearchTerms TEXT;");
        }
        if (!tableInfo.Any(c => c.Name.Equals("AiSummary", StringComparison.OrdinalIgnoreCase)))
        {
            connection.Execute("ALTER TABLE Profiles ADD COLUMN AiSummary TEXT;");
        }
        if (!tableInfo.Any(c => c.Name.Equals("SkillsJson", StringComparison.OrdinalIgnoreCase)))
        {
            connection.Execute("ALTER TABLE Profiles ADD COLUMN SkillsJson TEXT;");
        }

        // Create Jobs table
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS Jobs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Source INTEGER NOT NULL,
                ExternalUrl TEXT UNIQUE NOT NULL,
                ContentHash TEXT UNIQUE NOT NULL,
                Title TEXT NOT NULL,
                Company TEXT NOT NULL,
                Location TEXT NOT NULL,
                WorkModel INTEGER NOT NULL,
                ContactInfo TEXT,
                MatchScore INTEGER NOT NULL,
                MatchReason TEXT,
                Status INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );
        ");

        // Create SearchRuns table
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS SearchRuns (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProfileId INTEGER NOT NULL,
                SelectedLocation TEXT NOT NULL,
                WorkModelsJson TEXT NOT NULL,
                RequestedCount INTEGER NOT NULL,
                NewJobsFound INTEGER NOT NULL,
                RunAt TEXT NOT NULL,
                FOREIGN KEY(ProfileId) REFERENCES Profiles(Id)
            );
        ");

        // Create UkSponsors table and indexes
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS UkSponsors (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                OrganisationName TEXT NOT NULL,
                NormalizedName TEXT NOT NULL,
                TownCity TEXT,
                County TEXT,
                TypeRating TEXT,
                Route TEXT,
                LastUpdatedUtc TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_UkSponsors_NormalizedName ON UkSponsors(NormalizedName);
            CREATE INDEX IF NOT EXISTS IX_UkSponsors_TownCity ON UkSponsors(TownCity);
            CREATE INDEX IF NOT EXISTS IX_UkSponsors_Route ON UkSponsors(Route);
        ");

        // Seed default profile if none exists
        var profileCount = connection.ExecuteScalar<int>("SELECT COUNT(1) FROM Profiles;");
        if (profileCount == 0)
        {
            connection.Execute(@"
                INSERT INTO Profiles (Name, CvText, RawCvText, SearchTerms, AiSummary, SkillsJson, ExtractedKeywordsJson, CreatedAt)
                VALUES (@Name, @CvText, @RawCvText, @SearchTerms, @AiSummary, @SkillsJson, @ExtractedKeywordsJson, @CreatedAt);
            ", new
            {
                Name = "Default Software Engineer",
                CvText = "Senior Software Engineer with 6+ years of experience in .NET 8, C#, Blazor, Clean Architecture, SQL, SQLite, Dapper, REST APIs, Microservices, and Agile methodologies.",
                RawCvText = "Senior Software Engineer with 6+ years of experience in .NET 8, C#, Blazor, Clean Architecture, SQL, SQLite, Dapper, REST APIs, Microservices, and Agile methodologies.",
                SearchTerms = ".NET Developer, Senior Software Engineer, Backend Engineer",
                AiSummary = "Senior Software Engineer with 6+ years of experience in backend development and .NET ecosystem.",
                SkillsJson = "[\".NET 8\", \"C#\", \"Blazor\", \"Clean Architecture\", \"SQL\", \"SQLite\", \"Dapper\"]",
                ExtractedKeywordsJson = "[\".NET 8\", \"C#\", \"Blazor\", \"Clean Architecture\", \"SQL\", \"SQLite\", \"Dapper\"]",
                CreatedAt = DateTime.UtcNow.ToString("O")
            });
        }
    }

    private class ColumnInfo
    {
        public string Name { get; set; } = string.Empty;
    }
}
