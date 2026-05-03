using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace SubscriptionService.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> emailSettings, ILogger<EmailService> logger)
    {
        _emailSettings = emailSettings.Value;
        _logger = logger;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_emailSettings.FromName, _emailSettings.FromEmail));
        message.To.Add(new MailboxAddress("", to));
        message.Subject = subject;

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = body
        };
        message.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(_emailSettings.SmtpServer, _emailSettings.SmtpPort, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_emailSettings.Username, _emailSettings.Password);
            await client.SendAsync(message);
            _logger.LogInformation("Email sent to {To}", to);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To}", to);
            throw;
        }
        finally
        {
            if (client.IsConnected)
            {
                await client.DisconnectAsync(true);
            }
        }
    }

    public async Task SendPaymentConfirmationEmailAsync(string to, string userName, string planName, decimal amount, string features)
    {
        // Parse features JSON array into a list
        var featuresList = new List<string>();
        try
        {
            var parsed = System.Text.Json.JsonSerializer.Deserialize<List<string>>(features);
            if (parsed != null) featuresList = parsed;
        }
        catch { /* If parsing fails, show no features */ }

        var featuresHtml = featuresList.Count > 0
            ? "<h3>Features Included</h3><ul>" + string.Join("", featuresList.Select(f => $"<li style='padding: 4px 0;'>{f}</li>")) + "</ul>"
            : "";

        var subject = "Payment Confirmation - Intervyo Subscription";
        var body = $@"
        <h1>Payment Confirmed</h1>
        <p>Hi {userName},</p>
        <p>Thank you for your payment! Your subscription has been successfully activated.</p>
        
        <div style='background-color: #f5f5f5; padding: 15px; border-radius: 5px; margin: 20px 0;'>
            <h3>Subscription Details</h3>
            <p><strong>Plan:</strong> {planName}</p>
            <p><strong>Amount Paid:</strong> ₹{amount:F2}</p>
            <p><strong>Payment Date:</strong> {DateTime.UtcNow:F}</p>
            <p><strong>Status:</strong> <span style='color: green; font-weight: bold;'>Confirmed</span></p>
            {featuresHtml}
        </div>
        
        <p>You now have full access to all features in your plan. You can start practicing interviews and assessments immediately.</p>
        
        <p>If you have any questions or need support, please reach out to our team.</p>
        
        <br>
        <p>Best regards,<br><strong>Intervyo Team</strong></p>
        ";
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendSubscriptionCancellationEmailAsync(string to, string? userName, string planName, DateTime cancelledAt)
    {
        var subject = "Subscription Cancelled - Intervyo";
        var displayName = string.IsNullOrWhiteSpace(userName) ? "Subscriber" : userName;
        var body = $@"
        <h1>Subscription Cancelled</h1>
        <p>Hi {displayName},</p>
        <p>Your subscription has been cancelled successfully.</p>
        
        <div style='background-color: #f5f5f5; padding: 15px; border-radius: 5px; margin: 20px 0;'>
            <h3>Subscription Details</h3>
            <p><strong>Plan:</strong> {planName}</p>
            <p><strong>Cancelled At:</strong> {cancelledAt:F}</p>
            <p><strong>Status:</strong> <span style='color: red; font-weight: bold;'>Cancelled</span></p>
        </div>
        
        <p>If you change your mind, you can re-subscribe at any time.</p>
        
        <p>If you have any questions or need assistance, please contact our support team.</p>
        
        <br>
        <p>Best regards,<br><strong>Intervyo Team</strong></p>
        ";
        await SendEmailAsync(to, subject, body);
    }
}

public class EmailSettings
{
    public string SmtpServer { get; set; } = string.Empty;
    public int SmtpPort { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
}
