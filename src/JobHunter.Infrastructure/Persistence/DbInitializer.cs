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
                ExtractedKeywordsJson TEXT,
                CreatedAt TEXT NOT NULL
            );
        ");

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

        // Seed default profile if none exists
        var profileCount = connection.ExecuteScalar<int>("SELECT COUNT(1) FROM Profiles;");
        if (profileCount == 0)
        {
            connection.Execute(@"
                INSERT INTO Profiles (Name, CvText, ExtractedKeywordsJson, CreatedAt)
                VALUES (@Name, @CvText, @ExtractedKeywordsJson, @CreatedAt);
            ", new
            {
                Name = "Default Software Engineer",
                CvText = "Senior Software Engineer with 6+ years of experience in .NET 8, C#, Blazor, Clean Architecture, SQL, SQLite, Dapper, REST APIs, Microservices, and Agile methodologies.",
                ExtractedKeywordsJson = "[\".NET 8\", \"C#\", \"Blazor\", \"Clean Architecture\", \"SQL\", \"SQLite\", \"Dapper\"]",
                CreatedAt = DateTime.UtcNow.ToString("O")
            });
        }
    }
}
