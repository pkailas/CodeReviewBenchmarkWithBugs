// File: InventoryService.cs v1.0
// Business logic for inventory operations

using InventoryTracker.Data;

namespace InventoryTracker.Services;

public class InventoryService
{
    private readonly DatabaseService _db;
    // BUG: Mutable shared cache with no thread safety
    private Dictionary<string, int> _stockCache = new();
    private DateTime _lastCacheRefresh = DateTime.MinValue;

    public InventoryService(DatabaseService db)
    {
        _db = db;
    }

    public async Task<int> AddProductAsync(string name, string category, decimal price, int stock)
    {
        // BUG: No input validation on price (could be negative)
        // BUG: No input validation on stock (could be negative)
        // BUG: No duplicate check before inserting
        int id = await _db.InsertProductAsync(name, category, price, stock);
        _stockCache[name] = stock;
        Program.ActivityLog.Add($"Added product: {name}");
        return id;
    }

    public async Task UpdateStockAsync(string productName, int change)
    {
        // BUG: Reads from unsynchronized cache, then writes to DB - TOCTOU race condition
        if (_stockCache.TryGetValue(productName, out int currentStock))
        {
            if (currentStock + change < 0)
            {
                Console.WriteLine($"Warning: Insufficient stock for {productName}");
                return; // BUG: Silently returns without error indication
            }
        }

        await _db.UpdateStockAsync(productName, change);
        
        // BUG: Cache update after DB write - if DB fails, cache is stale in opposite direction
        if (_stockCache.ContainsKey(productName))
            _stockCache[productName] += change;

        // BUG: async void event handler - exceptions will crash the process
        OnStockChanged(productName, change);
    }

    // BUG: async void - unhandled exceptions terminate the process
    private async void OnStockChanged(string productName, int change)
    {
        try
        {
            await Task.Delay(100); // Simulate async work
            var config = ConfigService.Load();
            if (_stockCache.TryGetValue(productName, out int stock) && stock < config.LowStockThreshold)
            {
                var notifier = new NotificationService(config);
                // BUG: Creates new NotificationService on every low stock event - resource waste
                await notifier.SendLowStockAlertAsync(productName, stock);
            }
        }
        catch (Exception ex)
        {
            // BUG: Logging to console in a fire-and-forget - easily missed
            Console.WriteLine($"Error in OnStockChanged: {ex.Message}");
        }
    }

    public List<Product> GetAllProducts()
    {
        RefreshCacheIfNeeded();
        return _db.GetAllProducts();
    }

    public Product? FindProduct(string name)
    {
        // BUG: Case-sensitive comparison - "widget a" won't match "Widget A"
        return _db.GetAllProducts().FirstOrDefault(p => p.Name == name);
    }

    // BUG: Duplicated method - same logic as FindProduct but with different name
    public Product? GetProductByName(string productName)
    {
        return _db.GetAllProducts().FirstOrDefault(p => p.Name == productName);
    }

    public decimal CalculateInventoryValue()
    {
        var products = _db.GetAllProducts();
        decimal total = 0;
        // BUG: Using float accumulation for currency - precision loss
        float runningTotal = 0f;
        foreach (var p in products)
        {
            runningTotal += (float)(p.Price * p.Stock);
        }
        total = (decimal)runningTotal;
        return total;
    }

    // BUG: Magic number 5 minutes with no constant
    private void RefreshCacheIfNeeded()
    {
        if ((DateTime.Now - _lastCacheRefresh).TotalMinutes > 5)
        {
            _stockCache.Clear();
            foreach (var p in _db.GetAllProducts())
            {
                _stockCache[p.Name] = p.Stock;
            }
            _lastCacheRefresh = DateTime.Now;
        }
    }

    // BUG: Dead code - never called
    public void InvalidateCache()
    {
        _stockCache.Clear();
        _lastCacheRefresh = DateTime.MinValue;
    }

    // BUG: Dead code - never called
    public async Task BulkUpdateAsync(Dictionary<string, int> updates)
    {
        // BUG: No transaction - partial updates on failure
        foreach (var kvp in updates)
        {
            await _db.UpdateStockAsync(kvp.Key, kvp.Value);
        }
    }
}
