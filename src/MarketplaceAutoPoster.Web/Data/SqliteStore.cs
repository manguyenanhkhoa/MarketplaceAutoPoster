using MarketplaceAutoPoster.Web.Models;
using Microsoft.Data.Sqlite;

namespace MarketplaceAutoPoster.Web.Data;

public sealed class SqliteStore
{
    private readonly string _connectionString;

    public SqliteStore(IConfiguration configuration)
    {
        var configured = configuration["MPA_DATA_DIR"] ?? Environment.GetEnvironmentVariable("MPA_DATA_DIR");
        var dataDirectory = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarketplaceAutoPoster")
            : Path.GetFullPath(configured);
        Directory.CreateDirectory(dataDirectory);
        var databasePath = Path.Combine(dataDirectory, "marketplace.db");
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString();
        Initialize();
    }

    private SqliteConnection OpenConnection() => new(_connectionString);

    private void Initialize()
    {
        using var connection = OpenConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Listings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Price REAL NOT NULL DEFAULT 0,
                Description TEXT NOT NULL DEFAULT '',
                Location TEXT NOT NULL DEFAULT '',
                Category TEXT NOT NULL DEFAULT '',
                ImagePaths TEXT NOT NULL DEFAULT '',
                Status TEXT NOT NULL DEFAULT 'Draft',
                UpdatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS ScheduledPosts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ListingId INTEGER NOT NULL,
                ScheduledAtUtc TEXT NOT NULL,
                Status TEXT NOT NULL DEFAULT 'Pending',
                Notes TEXT NOT NULL DEFAULT '',
                CreatedAt TEXT NOT NULL,
                FOREIGN KEY(ListingId) REFERENCES Listings(Id) ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS IX_ScheduledPosts_Status_ScheduledAtUtc
                ON ScheduledPosts(Status, ScheduledAtUtc);
            """;
        command.ExecuteNonQuery();
    }

    public async Task<IReadOnlyList<ListingDto>> GetListingsAsync(CancellationToken ct)
    {
        var result = new List<ListingDto>();
        await using var connection = OpenConnection();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id,Title,Price,Description,Location,Category,ImagePaths,Status,UpdatedAt FROM Listings ORDER BY Id DESC";
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) result.Add(ReadListing(reader));
        return result;
    }

    public async Task<ListingDto?> GetListingAsync(int id, CancellationToken ct)
    {
        await using var connection = OpenConnection();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id,Title,Price,Description,Location,Category,ImagePaths,Status,UpdatedAt FROM Listings WHERE Id=$id";
        command.Parameters.AddWithValue("$id", id);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? ReadListing(reader) : null;
    }

    public async Task<ListingDto> CreateListingAsync(ListingInput input, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await using var connection = OpenConnection();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Listings(Title,Price,Description,Location,Category,ImagePaths,Status,UpdatedAt)
            VALUES($title,$price,$description,$location,$category,$images,$status,$updated);
            SELECT last_insert_rowid();
            """;
        AddListingParameters(command, input, now);
        var id = Convert.ToInt32(await command.ExecuteScalarAsync(ct));
        return (await GetListingAsync(id, ct))!;
    }

    public async Task<ListingDto?> UpdateListingAsync(int id, ListingInput input, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await using var connection = OpenConnection();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Listings SET Title=$title,Price=$price,Description=$description,Location=$location,
                Category=$category,ImagePaths=$images,Status=$status,UpdatedAt=$updated WHERE Id=$id
            """;
        AddListingParameters(command, input, now);
        command.Parameters.AddWithValue("$id", id);
        if (await command.ExecuteNonQueryAsync(ct) == 0) return null;
        return await GetListingAsync(id, ct);
    }

    public async Task<bool> DeleteListingAsync(int id, CancellationToken ct)
    {
        await using var connection = OpenConnection();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Listings WHERE Id=$id";
        command.Parameters.AddWithValue("$id", id);
        return await command.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<IReadOnlyList<ScheduleDto>> GetSchedulesAsync(CancellationToken ct)
    {
        var result = new List<ScheduleDto>();
        await using var connection = OpenConnection();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.Id,s.ListingId,l.Title,s.ScheduledAtUtc,s.Status,s.Notes,s.CreatedAt
            FROM ScheduledPosts s INNER JOIN Listings l ON l.Id=s.ListingId
            ORDER BY s.ScheduledAtUtc
            """;
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) result.Add(ReadSchedule(reader));
        return result;
    }

    public async Task<ScheduleDto> CreateScheduleAsync(ScheduleInput input, CancellationToken ct)
    {
        await using var connection = OpenConnection();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO ScheduledPosts(ListingId,ScheduledAtUtc,Status,Notes,CreatedAt)
            VALUES($listingId,$scheduled,'Pending',$notes,$created);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$listingId", input.ListingId);
        command.Parameters.AddWithValue("$scheduled", input.ScheduledAtUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$notes", input.Notes?.Trim() ?? "");
        command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
        var id = Convert.ToInt32(await command.ExecuteScalarAsync(ct));
        var result = await GetSchedulesAsync(ct);
        return result.First(x => x.Id == id);
    }

    public async Task<bool> CancelScheduleAsync(int id, CancellationToken ct)
    {
        await using var connection = OpenConnection();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE ScheduledPosts SET Status='Cancelled' WHERE Id=$id AND Status='Pending'";
        command.Parameters.AddWithValue("$id", id);
        return await command.ExecuteNonQueryAsync(ct) > 0;
    }

    private static void AddListingParameters(SqliteCommand command, ListingInput input, DateTime now)
    {
        command.Parameters.AddWithValue("$title", input.Title.Trim());
        command.Parameters.AddWithValue("$price", input.Price);
        command.Parameters.AddWithValue("$description", input.Description?.Trim() ?? "");
        command.Parameters.AddWithValue("$location", input.Location?.Trim() ?? "");
        command.Parameters.AddWithValue("$category", input.Category?.Trim() ?? "Property Rentals");
        command.Parameters.AddWithValue("$images", input.ImagePaths?.Trim() ?? "");
        command.Parameters.AddWithValue("$status", string.IsNullOrWhiteSpace(input.Status) ? "Draft" : input.Status.Trim());
        command.Parameters.AddWithValue("$updated", now.ToString("O"));
    }

    private static ListingDto ReadListing(SqliteDataReader reader) => new(
        reader.GetInt32(0), reader.GetString(1), reader.GetDecimal(2), reader.GetString(3),
        reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7),
        DateTime.Parse(reader.GetString(8), null, System.Globalization.DateTimeStyles.RoundtripKind));

    private static ScheduleDto ReadSchedule(SqliteDataReader reader) => new(
        reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
        DateTimeOffset.Parse(reader.GetString(3)), reader.GetString(4), reader.GetString(5),
        DateTimeOffset.Parse(reader.GetString(6)));
}
