// File: ReportService.cs v1.0
// Report generation for inventory data

using System.Text;
using InventoryTracker.Data;

namespace InventoryTracker.Services;

public class ReportService
{
    private readonly DatabaseService _db;

    public ReportService(DatabaseService db)
    {
        _db = db;
    }

    public InventoryReport GenerateInventoryReport()
    {
        var products = _db.GetAllProducts();
        var report = new InventoryReport
        {
            GeneratedAt = DateTime.Now,
            TotalProducts = products.Count,
            TotalValue = products.Sum(p => p.Price * p.Stock),
            Categories = products.GroupBy(p => p.Category)
                .ToDictionary(g => g.Key ?? "Uncategorized", g => g.Count()),
            Products = products
        };

        // BUG: Logging the report to a file but not closing the StreamWriter
        var writer = new StreamWriter("report_log.txt", append: true);
        writer.WriteLine($"[{DateTime.Now}] Report generated: {report.TotalProducts} products, ${report.TotalValue:F2} total value");
        // BUG: writer never flushed or disposed - data may be lost

        return report;
    }

    public string GenerateTextReport()
    {
        var products = _db.GetAllProducts();
        var sb = new StringBuilder();
        sb.AppendLine("=== INVENTORY REPORT ===");
        sb.AppendLine($"Generated: {DateTime.Now}");
        sb.AppendLine();

        // BUG: Duplicated price formatting logic - also in Product.FormattedPrice
        foreach (var p in products)
        {
            sb.AppendLine($"  {p.Name,-30} {FormatPrice(p.Price),12} x {p.Stock,5} = {FormatPrice(p.Price * p.Stock),14}");
        }

        sb.AppendLine();
        sb.AppendLine($"  {"TOTAL",-30} {"",12}   {"",5}   {FormatPrice(products.Sum(p => p.Price * p.Stock)),14}");

        return sb.ToString();
    }

    // BUG: Dead code - GenerateHtmlReport is never called
    public string GenerateHtmlReport()
    {
        var products = _db.GetAllProducts();
        var sb = new StringBuilder();
        sb.AppendLine("<html><body>");
        sb.AppendLine("<h1>Inventory Report</h1>");
        sb.AppendLine("<table border='1'>");
        sb.AppendLine("<tr><th>Name</th><th>Category</th><th>Price</th><th>Stock</th><th>Value</th></tr>");

        foreach (var p in products)
        {
            // BUG: No HTML encoding - XSS vulnerability if product names contain HTML
            sb.AppendLine($"<tr><td>{p.Name}</td><td>{p.Category}</td><td>{FormatPrice(p.Price)}</td><td>{p.Stock}</td><td>{FormatPrice(p.Price * p.Stock)}</td></tr>");
        }

        sb.AppendLine("</table>");
        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    // BUG: Duplicated with Product.FormattedPrice
    public static string FormatPrice(decimal price) => $"${price:F2}";

    // BUG: Dead code - never called
    public Dictionary<string, decimal> GetCategoryValues()
    {
        var products = _db.GetAllProducts();
        return products.GroupBy(p => p.Category ?? "Uncategorized")
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Price * p.Stock));
    }
}

public class InventoryReport
{
    public DateTime GeneratedAt { get; set; }
    public int TotalProducts { get; set; }
    public decimal TotalValue { get; set; }
    public Dictionary<string, int> Categories { get; set; } = new();
    public List<Product> Products { get; set; } = new();
}
