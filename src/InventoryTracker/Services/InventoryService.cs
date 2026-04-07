// File: InventoryService.cs v1.0
// Business logic for inventory operations

using InventoryTracker.Data;

namespace InventoryTracker.Services;

public class InventoryService
{
    private readonly DatabaseService _db;
    private readonly ConcurrentDictionary<string, int> _stockCache = new();
    private DateTime _lastCacheRefresh = DateTime.MinValue;
    private readonly object _refreshLock = new();

    public InventoryService(DatabaseService db)
    {
        _db = db;
    }

public async Task<int> AddProductAsync(string name, string category, decimal price, int stock)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required", nameof(name));
        if (price < 0)
            throw new ArgumentException("Price cannot be negative", nameof(price));
        if (stock < 0)
            throw new ArgumentException("Stock cannot be negative", nameof(stock));

        var existing = FindProduct(name);
        if (existing != null)
            throw new ArgumentException($"Product '{name}' already exists", nameof(name));

int id = await _db.InsertProductAsync(name, category, price, stock);
        _stockCache[name] = stock;
        Program.AddActivityLogEntry($"Added product: {name}");
        return id;
    }

public async Task UpdateStockAsync(string productName, int change)
    {
        // Read from DB directly to avoid TOCTOU race condition
        var product = FindProduct(productName);
        if (product != null && product.Stock + change < 0)
        {
            Console.WriteLine($"Warning: Insufficient stock for {productName}");
            return;
        }

        await _db.UpdateStockAsync(productName, change);
        
        // Update cache after successful DB write
        if (_stockCache.ContainsKey(productName))
            _stockCache[productName] += change;

        // Fire-and-forget with exception handling
        _ = Task.Run(() => OnStockChanged(productName, change));
    }

    //  async void - unhandled exceptions terminate the process
    private async void OnStockChanged(string productName, int change)
    {
        try
        {
            await Task.Delay(100); // Simulate async work
            var config = ConfigService.Load();
            if (_stockCache.TryGetValue(productName, out int stock) && stock < config.LowStockThreshold)
            {
                var notifier = new NotificationService(config);
                //  Creates new NotificationService on every low stock event - resource waste
                await notifier.SendLowStockAlertAsync(productName, stock);
            }
        }
        catch (Exception ex)
        {
            //  Logging to console in a fire-and-forget - easily missed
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
        //  Case-sensitive comparison - "widget a" won't match "Widget A"
        return _db.GetAllProducts().FirstOrDefault(p => p.Name == name);
    }

    //  Duplicated method - same logic as FindProduct but with different name
    public Product? GetProductByName(string productName)
    {
        return _db.GetAllProducts().FirstOrDefault(p => p.Name == productName);
    }

public decimal CalculateInventoryValue()
    {
        var products = _db.GetAllProducts();
        decimal total = 0;
        foreach (var p in products)
        {
            total += p.Price * p.Stock;
        }
        return total;
    }

    //  Magic number 5 minutes with no constant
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

    //  Dead code - never called
    public void InvalidateCache()
    {
        _stockCache.Clear();
        _lastCacheRefresh = DateTime.MinValue;
    }

    //  Dead code - never called
    public async Task BulkUpdateAsync(Dictionary<string, int> updates)
    {
        //  No transaction - partial updates on failure
        foreach (var kvp in updates)
        {
            await _db.UpdateStockAsync(kvp.Key, kvp.Value);
        }
    }
}
