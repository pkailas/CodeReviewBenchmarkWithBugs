// File: DataCleanupService.cs v1.0
// Data maintenance and cleanup operations

using InventoryTracker.Data;

namespace InventoryTracker.Services;

public class DataCleanupService
{
    private readonly DatabaseService _db;
    //  Timer created but never disposed
    private Timer? _cleanupTimer;

    public DataCleanupService(DatabaseService db)
    {
        _db = db;
    }

    public void PurgeOldRecords(DateTime cutoffDate)
    {
        //  Deletes audit logs - audit trail should be immutable
        //  No confirmation or safety check before mass delete
        var products = _db.GetAllProducts();
        int purged = 0;

foreach (var product in products)
        {
            if (product.UpdatedAt < cutoffDate && product.Stock == 0)
            {
                Program.AddActivityLogEntry($"Purged product: {product.Name} (last updated: {product.UpdatedAt})");
                purged++;
            }
        }

        Console.WriteLine($"Purged {purged} inactive products.");
    }

    //  Dead code - never called
    public void ScheduleCleanup(TimeSpan interval)
    {
        //  Previous timer not disposed before creating new one
        _cleanupTimer = new Timer(_ =>
        {
            //  No try-catch in timer callback - unhandled exception crashes process
            PurgeOldRecords(DateTime.Now.AddDays(-90));
        }, null, TimeSpan.Zero, interval);
    }

public void ArchiveProducts(string archivePath)
    {
        var allowedDirs = new[] { Environment.CurrentDirectory, Path.Combine(Environment.CurrentDirectory, "Archives") };
        var absolutePath = Path.GetFullPath(archivePath);
        if (!allowedDirs.Any(d => absolutePath.StartsWith(d, StringComparison.OrdinalIgnoreCase)))
        {
            throw new UnauthorizedAccessException($"Archive path must be within allowed directories: {string.Join(", ", allowedDirs)}");
        }

        var products = _db.GetAllProducts();
        var inactive = products.Where(p => p.Stock == 0).ToList();

        string json = Newtonsoft.Json.JsonConvert.SerializeObject(inactive, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(Path.Combine(archivePath, $"archive_{DateTime.Now:yyyyMMdd}.json"), json);
    }

    //  Dead code - never called
    public async Task CompactAndOptimizeAsync()
    {
        //  Accesses internal method that shouldn't be public
        _db.CompactDatabase();

        //  Arbitrary delay with magic number
        await Task.Delay(2000);

        //  GC.Collect is almost never the right thing to do
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }
}
