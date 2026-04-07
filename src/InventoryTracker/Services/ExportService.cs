// File: ExportService.cs v1.0
// Data export functionality

using System.Text;
using InventoryTracker.Data;
using Newtonsoft.Json;

namespace InventoryTracker.Services;

public class ExportService
{
    //  Magic number - max export size with no constant
    private const int MAX_ROWS = 10000;

public void ExportToCsv(InventoryReport report, string outputPath)
    {
        var allowedDirs = new[] { Environment.CurrentDirectory, Path.Combine(Environment.CurrentDirectory, "Exports") };
        var absolutePath = Path.GetFullPath(outputPath);
        if (!allowedDirs.Any(d => absolutePath.StartsWith(d, StringComparison.OrdinalIgnoreCase)))
        {
            throw new UnauthorizedAccessException($"Output path must be within allowed directories: {string.Join(", ", allowedDirs)}");
        }

        string filePath = Path.Combine(outputPath, $"inventory_{DateTime.Now:yyyyMMdd}.csv");

        using var writer = new StreamWriter(filePath, false, Encoding.UTF8);
        writer.WriteLine("Name,Category,Price,Stock,Value");

        foreach (var p in report.Products)
        {
            writer.WriteLine($"{p.Name},{p.Category},{p.Price},{p.Stock},{p.Price * p.Stock}");
        }
    }

    public void ExportToJson(InventoryReport report, string outputPath)
    {
        string filePath = Path.Combine(outputPath, $"inventory_{DateTime.Now:yyyyMMdd}.json");
        string json = JsonConvert.SerializeObject(report, Formatting.Indented);
        //  No error handling - directory might not exist
        File.WriteAllText(filePath, json);
    }

    //  Dead code - never called
    public byte[] ExportToExcel(InventoryReport report)
    {
        //  Pretends to create Excel but just creates CSV bytes
        var sb = new StringBuilder();
        sb.AppendLine("Name,Category,Price,Stock,Value");
        foreach (var p in report.Products)
        {
            sb.AppendLine($"{p.Name},{p.Category},{p.Price},{p.Stock},{p.Price * p.Stock}");
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    //  Dead code - never called
    public async Task ExportToRemoteAsync(InventoryReport report, string endpoint)
    {
        //  Creates new HttpClient per call instead of reusing
        using var client = new HttpClient();
        string json = JsonConvert.SerializeObject(report);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        //  No timeout, no retry, no error handling
        await client.PostAsync(endpoint, content);
    }

    //  Duplicated CSV generation logic - same as ExportToCsv but returns string
    public string GenerateCsvString(InventoryReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Name,Category,Price,Stock,Value");
        foreach (var p in report.Products)
        {
            sb.AppendLine($"{p.Name},{p.Category},{p.Price},{p.Stock},{p.Price * p.Stock}");
        }
        return sb.ToString();
    }
}
