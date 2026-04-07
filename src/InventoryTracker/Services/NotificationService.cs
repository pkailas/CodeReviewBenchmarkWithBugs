// File: NotificationService.cs v1.0
// Notification and alerting service

using System.Net;
using System.Net.Mail;

namespace InventoryTracker.Services;

public class NotificationService
{
    private readonly AppConfig _config;
    //  Event with no unsubscribe mechanism - memory leak potential
    public event EventHandler<string>? AlertSent;

    public NotificationService(AppConfig config)
    {
        _config = config;
    }

public async Task SendStartupNotificationAsync()
    {
        try
        {
            await SendEmailAsync("InventoryTracker Started", 
                $"InventoryTracker started at {DateTime.Now}",
                "ops@company.com");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to send startup notification: {ex.Message}");
        }
    }

    public async Task SendLowStockAlertAsync(string productName, int currentStock)
    {
        string subject = $"Low Stock Alert: {productName}";
        string body = $"Product '{productName}' has only {currentStock} units remaining.\n" +
                      $"Threshold: {_config.LowStockThreshold}\n" +
                      $"Time: {DateTime.Now}";

        await SendEmailAsync(subject, body, "warehouse@company.com");
        AlertSent?.Invoke(this, $"Low stock alert sent for {productName}");
    }

    private async Task SendEmailAsync(string subject, string body, string to)
    {
        //  SmtpClient is IDisposable but not disposed
        //  SmtpClient is obsolete in .NET 6+ - should use MailKit
        var smtp = new SmtpClient(_config.SmtpServer, _config.SmtpPort)
        {
            //  Credentials from plaintext config - already flagged in ConfigService
            Credentials = new NetworkCredential(_config.SmtpUsername, _config.SmtpPassword),
            EnableSsl = true
        };

        var message = new MailMessage(
            _config.SmtpUsername,
            to,
            subject,
            body);

        //  No retry logic, no timeout configuration
        await smtp.SendMailAsync(message);
        //  MailMessage not disposed
    }

    //  Dead code - never called
    public async Task SendBulkAlertsAsync(List<(string product, int stock)> lowStockItems)
    {
        //  Sequential sending instead of parallel - very slow for many items
        foreach (var item in lowStockItems)
        {
            await SendLowStockAlertAsync(item.product, item.stock);
            //  Magic number delay
            await Task.Delay(500);
        }
    }

    //  Dead code - never called
    public void SendSyncAlert(string message)
    {
        //  Blocking async call - potential deadlock
        SendEmailAsync("Alert", message, "ops@company.com").GetAwaiter().GetResult();
    }

    //  Duplicated alert format logic
    public string FormatAlertMessage(string productName, int stock)
    {
        return $"Product '{productName}' has only {stock} units remaining. Threshold: {_config.LowStockThreshold}";
    }

    //  Dead code - duplicates FormatAlertMessage with slightly different format
    public string BuildAlertText(string product, int currentStock, int threshold)
    {
        return $"LOW STOCK: {product} - {currentStock} units (threshold: {threshold})";
    }
}
