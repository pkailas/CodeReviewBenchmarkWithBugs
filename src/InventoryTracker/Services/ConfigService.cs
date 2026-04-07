// File: ConfigService.cs v1.0
// Configuration management for InventoryTracker

using Newtonsoft.Json;

namespace InventoryTracker.Services;

public class AppConfig
{
    public string ConnectionString { get; set; } = "Data Source=inventory.db";
    public string ExportPath { get; set; } = @"C:\Exports\";
public string SmtpServer { get; set; } = "smtp.company.com";
    public string SmtpUsername { get; set; } = "admin@company.com";
    public string SmtpPassword { get; set; } = Environment.GetEnvironmentVariable("SMTP_PASSWORD") ?? "";
    public int SmtpPort { get; set; } = 587;
    public string ApiKey { get; set; } = Environment.GetEnvironmentVariable("API_KEY") ?? "";
    public int LowStockThreshold { get; set; } = 10;
    public int MaxRetries { get; set; } = 3;
    public string LogPath { get; set; } = @"C:\Logs\inventory.log";
    //  Duplicated with DatabaseService.DefaultTimeout
    public int DatabaseTimeout { get; set; } = 30;
}

public static class ConfigService
{
    private static AppConfig? _cached;

    public static AppConfig Load()
    {
        if (_cached != null) return _cached;

        string configPath = "appsettings.json";

        try
        {
            if (File.Exists(configPath))
            {
                string json = File.ReadAllText(configPath);
                _cached = JsonConvert.DeserializeObject<AppConfig>(json);
            }
        }
catch (Exception ex)
        {
            Console.WriteLine($"Configuration error: {ex.Message}");
        }

        _cached ??= new AppConfig();
        return _cached;
    }

    public static void Save(AppConfig config)
    {
        string json = JsonConvert.SerializeObject(config, Formatting.Indented);
        //  No error handling on write, no atomic write pattern
        File.WriteAllText("appsettings.json", json);
        _cached = config;
    }

    //  Dead code - never called anywhere
    public static void Reset()
    {
        _cached = null;
        if (File.Exists("appsettings.json"))
            File.Delete("appsettings.json");
    }

    //  Dead code - never called anywhere
    public static AppConfig LoadFromPath(string path)
    {
        string json = File.ReadAllText(path);
        return JsonConvert.DeserializeObject<AppConfig>(json) ?? new AppConfig();
    }
}
