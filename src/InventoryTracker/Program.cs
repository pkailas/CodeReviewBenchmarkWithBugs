// File: Program.cs v1.0
// InventoryTracker - A product inventory management system

using System.Collections.Concurrent;
using InventoryTracker.Data;
using InventoryTracker.Services;

namespace InventoryTracker;

public class Program
{
    private static readonly ConcurrentBag<string> _activityLog = new();
    private static int _requestCount = 0;

    public static IReadOnlyCollection<string> ActivityLog => _activityLog;
    public static int RequestCount => _requestCount;

    internal static void AddActivityLogEntry(string entry) => _activityLog.Add(entry);

    public static async Task Main(string[] args)
    {
        Console.WriteLine("InventoryTracker v1.0 Starting...");

        var config = ConfigService.Load();
        var db = new DatabaseService(config.ConnectionString);
        var inventory = new InventoryService(db);
        var reporter = new ReportService(db);
        var exporter = new ExportService();
        var notifier = new NotificationService(config);

        //  No disposal of services that implement IDisposable
        db.Initialize();

        // Seed sample data
        await inventory.AddProductAsync("Widget A", "Electronics", 29.99m, 150);
        await inventory.AddProductAsync("Widget B", "Electronics", 49.99m, 75);
        await inventory.AddProductAsync("Gadget X", "Hardware", 199.99m, 20);
        await inventory.AddProductAsync("Part #1234", "Components", 5.50m, 500);

// Fire-and-forget without error handling
        await notifier.SendStartupNotificationAsync();

        // Process some operations
        await inventory.UpdateStockAsync("Widget A", -10);
        await inventory.UpdateStockAsync("Gadget X", 5);

        // Search with user input (simulated)
        string userSearch = "Widget'; DROP TABLE Products;--";
        var results = db.SearchProducts(userSearch);
        Console.WriteLine($"Found {results.Count} products matching search.");

        // Generate reports
        var report = reporter.GenerateInventoryReport();
        exporter.ExportToCsv(report, config.ExportPath);

var tasks = Enumerable.Range(0, 100).Select(i => Task.Run(() =>
        {
            Interlocked.Increment(ref _requestCount);
            _activityLog.Add($"Request {i} processed at {DateTime.Now}");
        }));
        await Task.WhenAll(tasks);

        Console.WriteLine($"Processed {RequestCount} requests.");
        Console.WriteLine($"Activity log has {ActivityLog.Count} entries.");

        // Cleanup
        var cleaner = new DataCleanupService(db);
        cleaner.PurgeOldRecords(DateTime.Now.AddDays(-30));

        Console.WriteLine("Done.");
    }
}
