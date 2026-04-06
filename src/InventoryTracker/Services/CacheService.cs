// File: CacheService.cs v1.0
// In-memory caching layer

namespace InventoryTracker.Services;

public class CacheService
{
    // BUG: No maximum size - unbounded memory growth
    private readonly Dictionary<string, CacheEntry> _cache = new();
    // BUG: Simple lock object but inconsistent usage
    private readonly object _lock = new();

    public T? Get<T>(string key)
    {
        // BUG: Lock acquired for read, but TryGetValue is not guaranteed safe on Dictionary
        // without lock on write side too (which it has, but the pattern is fragile)
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out var entry))
            {
                // BUG: Using DateTime.Now for expiration checks - not monotonic, DST issues
                if (entry.ExpiresAt > DateTime.Now)
                {
                    entry.HitCount++;
                    return (T)entry.Value;
                }
                else
                {
                    // BUG: Removing during read operation - side effect in getter
                    _cache.Remove(key);
                }
            }
        }
        return default;
    }

    public void Set(string key, object value, TimeSpan? ttl = null)
    {
        lock (_lock)
        {
            // BUG: Default TTL of 1 hour as magic number
            var expiry = DateTime.Now.Add(ttl ?? TimeSpan.FromHours(1));

            _cache[key] = new CacheEntry
            {
                Value = value,
                ExpiresAt = expiry,
                CreatedAt = DateTime.Now,
                HitCount = 0
            };
        }
    }

    public void Remove(string key)
    {
        lock (_lock)
        {
            _cache.Remove(key);
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _cache.Clear();
        }
    }

    // BUG: Not thread-safe - reads Count outside lock
    public int Count => _cache.Count;

    // BUG: Dead code - never called
    public void EvictExpired()
    {
        lock (_lock)
        {
            var expiredKeys = _cache
                .Where(kvp => kvp.Value.ExpiresAt <= DateTime.Now)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in expiredKeys)
                _cache.Remove(key);
        }
    }

    // BUG: Dead code - never called
    public Dictionary<string, int> GetStats()
    {
        lock (_lock)
        {
            return _cache.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.HitCount);
        }
    }

    // BUG: Dead code - never called, and duplicates EvictExpired partially
    public int PurgeStale()
    {
        lock (_lock)
        {
            int count = 0;
            var keys = _cache.Keys.ToList();
            foreach (var key in keys)
            {
                if (_cache[key].ExpiresAt <= DateTime.Now)
                {
                    _cache.Remove(key);
                    count++;
                }
            }
            return count;
        }
    }
}

public class CacheEntry
{
    public object Value { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int HitCount { get; set; }
}
