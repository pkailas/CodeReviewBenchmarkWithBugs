// File: DataCleanupService.cs v1.0
// Data maintenance and cleanup operations

using InventoryTracker.Data;

namespace InventoryTracker.Services;

public class DataCleanupService
{
    private readonly DatabaseService _db;
    // BUG: Timer created but never disposed
    private Timer? _cleanupTimer;

    public DataCleanupService(DatabaseService db)
    {
        _db = db;
    }

    public void PurgeOldRecords(DateTime cutoffDate)
    {
        // BUG: Deletes audit logs - audit trail should be immutable
        // BUG: No confirmation or safety check before mass delete
        var products = _db.GetAllProducts();
        int purged = 0;

        foreach (var product in products)
        {
            if (product.UpdatedAt < cutoffDate && product.Stock == 0)
            {
                // BUG: Direct string format in what should be parameterized query
                // This just logs, but the pattern is dangerous
                Program.ActivityLog.Add($"Purged product: {product.Name} (last updated: {product.UpdatedAt})");
                purged++;
            }
        }

        Console.WriteLine($"Purged {purged} inactive products.");
    }

    // BUG: Dead code - never called
    public void ScheduleCleanup(TimeSpan interval)
    {
        // BUG: Previous timer not disposed before creating new one
        _cleanupTimer = new Timer(_ =>
        {
            // BUG: No try-catch in timer callback - unhandled exception crashes process
            PurgeOldRecords(DateTime.Now.AddDays(-90));
        }, null, TimeSpan.Zero, interval);
    }

    // BUG: Dead code - never called
    public void ArchiveProducts(string archivePath)
    {
        var products = _db.GetAllProducts();
        var inactive = products.Where(p => p.Stock == 0).ToList();

        // BUG: Path not validated - path traversal possible
        // BUG: File operations without error handling
        string json = Newtonsoft.Json.JsonConvert.SerializeObject(inactive, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(Path.Combine(archivePath, $"archive_{DateTime.Now:yyyyMMdd}.json"), json);
    }

    // BUG: Dead code - never called
    public async Task CompactAndOptimizeAsync()
    {
        // BUG: Accesses internal method that shouldn't be public
        _db.CompactDatabase();

        // BUG: Arbitrary delay with magic number
        await Task.Delay(2000);

        // BUG: GC.Collect is almost never the right thing to do
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }
}
