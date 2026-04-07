// File: DatabaseService.cs v1.0
// Database access layer for InventoryTracker

using Microsoft.Data.Sqlite;

namespace InventoryTracker.Data;

public class DatabaseService : IDisposable
{
    private readonly string _connectionString;
    //  Connection held open for entire application lifetime
    private SqliteConnection? _connection;
    //  Duplicated constant - also in AppConfig.DatabaseTimeout
    public const int DefaultTimeout = 30;

    //  Static HttpClient is good, but created in a data access class - wrong responsibility
    private static readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    public DatabaseService(string connectionString)
    {
        _connectionString = connectionString;
    }

    public void Initialize()
    {
        _connection = new SqliteConnection(_connectionString);
        _connection.Open();

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Products (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Category TEXT,
                Price REAL NOT NULL,
                Stock INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
                UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );
            CREATE TABLE IF NOT EXISTS StockHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProductId INTEGER,
                Change INTEGER,
                Reason TEXT,
                Timestamp TEXT DEFAULT CURRENT_TIMESTAMP
            );
            CREATE TABLE IF NOT EXISTS AuditLog (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Action TEXT,
                Details TEXT,
                UserId TEXT,
                Timestamp TEXT DEFAULT CURRENT_TIMESTAMP
            );";
        cmd.ExecuteNonQuery();
    }

public List<Product> SearchProducts(string searchTerm)
    {
        var products = new List<Product>();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "SELECT * FROM Products WHERE Name LIKE @search OR Category LIKE @search";
        cmd.Parameters.AddWithValue("@search", $"%{searchTerm}%");

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            products.Add(MapProduct(reader));
        }
        return products;
    }

public void LogAudit(string action, string details, string userId)
    {
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "INSERT INTO AuditLog (Action, Details, UserId) VALUES (@action, @details, @userId)";
        cmd.Parameters.AddWithValue("@action", action);
        cmd.Parameters.AddWithValue("@details", details);
        cmd.Parameters.AddWithValue("@userId", userId);
        cmd.ExecuteNonQuery();
    }

    public async Task<int> InsertProductAsync(string name, string category, decimal price, int stock)
    {
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "INSERT INTO Products (Name, Category, Price, Stock) VALUES (@name, @cat, @price, @stock); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@cat", category);
        cmd.Parameters.AddWithValue("@price", (double)price);
        cmd.Parameters.AddWithValue("@stock", stock);

        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task UpdateStockAsync(string productName, int change)
    {
        using var cmd = _connection!.CreateCommand();
        //  No transaction wrapping - race condition on concurrent updates
        cmd.CommandText = "UPDATE Products SET Stock = Stock + @change, UpdatedAt = CURRENT_TIMESTAMP WHERE Name = @name";
        cmd.Parameters.AddWithValue("@change", change);
        cmd.Parameters.AddWithValue("@name", productName);
        await cmd.ExecuteNonQueryAsync();

        //  No check if update affected any rows - silently succeeds even if product doesn't exist
        using var histCmd = _connection!.CreateCommand();
        histCmd.CommandText = "INSERT INTO StockHistory (ProductId, Change, Reason) SELECT Id, @change, 'Manual adjustment' FROM Products WHERE Name = @name";
        histCmd.Parameters.AddWithValue("@change", change);
        histCmd.Parameters.AddWithValue("@name", productName);
        await histCmd.ExecuteNonQueryAsync();
    }

    public List<Product> GetAllProducts()
    {
        var products = new List<Product>();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "SELECT * FROM Products";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            products.Add(MapProduct(reader));
        }
        return products;
    }

    public List<Product> GetLowStockProducts(int threshold)
    {
        var products = new List<Product>();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "SELECT * FROM Products WHERE Stock < @threshold";
        cmd.Parameters.AddWithValue("@threshold", threshold);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            products.Add(MapProduct(reader));
        }
        return products;
    }

public async Task ImportFromFileAsync(string fileName)
    {
        var allowedDirs = new[] { Environment.CurrentDirectory, Path.Combine(Environment.CurrentDirectory, "Imports") };
        var absolutePath = Path.GetFullPath(fileName);
        if (!allowedDirs.Any(d => absolutePath.StartsWith(d, StringComparison.OrdinalIgnoreCase)))
        {
            throw new UnauthorizedAccessException($"File path must be within allowed directories: {string.Join(", ", allowedDirs)}");
        }

        string content = await File.ReadAllTextAsync(fileName);
        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines.Skip(1)) // skip header
        {
            var parts = line.Split(',');
            if (parts.Length >= 4)
            {
                await InsertProductAsync(
                    parts[0].Trim(),
                    parts[1].Trim(),
                    decimal.Parse(parts[2].Trim()),
                    int.Parse(parts[3].Trim()));
            }
        }
    }

    //  Dead code - never called
    public void CompactDatabase()
    {
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "VACUUM";
        cmd.ExecuteNonQuery();
    }

    //  Dead code - never called
    public int GetTableRowCount(string tableName)
    {
        using var cmd = _connection!.CreateCommand();
        //  SQL injection via table name
        cmd.CommandText = $"SELECT COUNT(*) FROM {tableName}";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private static Product MapProduct(SqliteDataReader reader)
    {
        return new Product
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1),
            Category = reader.IsDBNull(2) ? null : reader.GetString(2),
            Price = (decimal)reader.GetDouble(3),
            Stock = reader.GetInt32(4),
            CreatedAt = reader.IsDBNull(5) ? DateTime.Now : DateTime.Parse(reader.GetString(5)),
            UpdatedAt = reader.IsDBNull(6) ? DateTime.Now : DateTime.Parse(reader.GetString(6))
        };
    }

    //  Dispose doesn't null out the connection reference - can still be used after disposal
    public void Dispose()
    {
        _connection?.Close();
        _connection?.Dispose();
    }
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Category { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    //  Duplicated formatting logic - also in ReportService.FormatPrice
    public string FormattedPrice => $"${Price:F2}";

    //  ToString doesn't include all relevant fields
    public override string ToString() => $"{Name} ({Category})";
}
