// File: CacheService.cs v1.0
// In-memory caching layer

namespace InventoryTracker.Services;

public class CacheService
{
    private const int MAX_CACHE_SIZE = 1000;
    private readonly Dictionary<string, CacheEntry> _cache = new();
    private readonly object _lock = new();

    public T? Get<T>(string key)
    {
        //  Lock acquired for read, but TryGetValue is not guaranteed safe on Dictionary
        // without lock on write side too (which it has, but the pattern is fragile)
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out var entry))
            {
                //  Using DateTime.Now for expiration checks - not monotonic, DST issues
                if (entry.ExpiresAt > DateTime.Now)
                {
                    entry.HitCount++;
                    return (T)entry.Value;
                }
                else
                {
                    //  Removing during read operation - side effect in getter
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
            var expiry = DateTime.Now.Add(ttl ?? TimeSpan.FromHours(1));

            if (!_cache.ContainsKey(key) && _cache.Count >= MAX_CACHE_SIZE)
            {
                var oldestKey = _cache.OrderBy(e => e.Value.CreatedAt).First().Key;
                _cache.Remove(oldestKey);
            }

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

public int Count
    {
        get
        {
            lock (_lock)
            {
                return _cache.Count;
            }
        }
    }

    //  Dead code - never called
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

    //  Dead code - never called
    public Dictionary<string, int> GetStats()
    {
        lock (_lock)
        {
            return _cache.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.HitCount);
        }
    }

    //  Dead code - never called, and duplicates EvictExpired partially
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
