// File: ExportService.cs v1.0
// Data export functionality

using System.Text;
using InventoryTracker.Data;
using Newtonsoft.Json;

namespace InventoryTracker.Services;

public class ExportService
{
    // BUG: Magic number - max export size with no constant
    private const int MAX_ROWS = 10000;

    public void ExportToCsv(InventoryReport report, string outputPath)
    {
        // BUG: Path traversal - outputPath not validated, could write anywhere
        // BUG: No directory existence check
        string filePath = Path.Combine(outputPath, $"inventory_{DateTime.Now:yyyyMMdd}.csv");

        // BUG: Using StreamWriter without using/dispose
        var writer = new StreamWriter(filePath, false, Encoding.UTF8);
        writer.WriteLine("Name,Category,Price,Stock,Value");

        foreach (var p in report.Products)
        {
            // BUG: No CSV escaping - commas or quotes in product names will corrupt the file
            writer.WriteLine($"{p.Name},{p.Category},{p.Price},{p.Stock},{p.Price * p.Stock}");
        }

        // BUG: Flush but no dispose - file handle leaked
        writer.Flush();
    }

    public void ExportToJson(InventoryReport report, string outputPath)
    {
        string filePath = Path.Combine(outputPath, $"inventory_{DateTime.Now:yyyyMMdd}.json");
        string json = JsonConvert.SerializeObject(report, Formatting.Indented);
        // BUG: No error handling - directory might not exist
        File.WriteAllText(filePath, json);
    }

    // BUG: Dead code - never called
    public byte[] ExportToExcel(InventoryReport report)
    {
        // BUG: Pretends to create Excel but just creates CSV bytes
        var sb = new StringBuilder();
        sb.AppendLine("Name,Category,Price,Stock,Value");
        foreach (var p in report.Products)
        {
            sb.AppendLine($"{p.Name},{p.Category},{p.Price},{p.Stock},{p.Price * p.Stock}");
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    // BUG: Dead code - never called
    public async Task ExportToRemoteAsync(InventoryReport report, string endpoint)
    {
        // BUG: Creates new HttpClient per call instead of reusing
        using var client = new HttpClient();
        string json = JsonConvert.SerializeObject(report);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        // BUG: No timeout, no retry, no error handling
        await client.PostAsync(endpoint, content);
    }

    // BUG: Duplicated CSV generation logic - same as ExportToCsv but returns string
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
