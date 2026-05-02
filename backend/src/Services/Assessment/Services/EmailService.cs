using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AssessmentService.Services;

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
            HtmlBody = body,
            TextBody = body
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

    public async Task SendTestScorecardEmailAsync(string to, string userName, string topicName, int score, int totalQuestions, double percentage, bool isPassed)
    {
        var statusColor = isPassed ? "green" : "red";
        var statusText = isPassed ? "PASSED" : "FAILED";
        var subject = $"Test Results - {topicName} - {statusText}";
        var percentage_str = Math.Round(percentage, 2);
        
        var body = $@"
        <html>
            <body style='font-family: Arial, sans-serif; color: #333;'>
                <div style='max-width: 600px; margin: 0 auto;'>
                    <h1 style='color: #2c3e50;'>🎯 Test Results - {topicName}</h1>
                    <p>Hi {userName},</p>
                    <p>Thank you for taking the test. Here are your results:</p>
                    
                    <div style='background-color: #f8f9fa; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 5px solid #{(isPassed ? "27ae60" : "e74c3c")};'>
                        <h2 style='color: {statusColor}; margin-top: 0;'>Status: <strong>{statusText}</strong></h2>
                        
                        <table style='width: 100%; border-collapse: collapse;'>
                            <tr style='border-bottom: 1px solid #ddd;'>
                                <td style='padding: 12px 0; font-weight: bold;'>Topic:</td>
                                <td style='padding: 12px 0;'>{topicName}</td>
                            </tr>
                            <tr style='border-bottom: 1px solid #ddd;'>
                                <td style='padding: 12px 0; font-weight: bold;'>Score:</td>
                                <td style='padding: 12px 0;'><strong>{score}/{totalQuestions}</strong> questions answered correctly</td>
                            </tr>
                            <tr style='border-bottom: 1px solid #ddd;'>
                                <td style='padding: 12px 0; font-weight: bold;'>Percentage:</td>
                                <td style='padding: 12px 0;'>
                                    <strong style='font-size: 18px; color: {statusColor};'>{percentage_str}%</strong>
                                </td>
                            </tr>
                            <tr>
                                <td style='padding: 12px 0; font-weight: bold;'>Completed At:</td>
                                <td style='padding: 12px 0;'>{DateTime.UtcNow:d MMMM yyyy, HH:mm:ss} UTC</td>
                            </tr>
                        </table>
                    </div>
                    
                    <div style='background-color: #ecf0f1; padding: 15px; border-radius: 5px; margin: 20px 0;'>
                        <h3 style='margin-top: 0;'>Performance Insights</h3>
                        {(isPassed 
                            ? $"<p>✅ Excellent! You have successfully passed the test with a score of {percentage_str}%. You're doing great!</p>" 
                            : $"<p>⚠️ You scored {percentage_str}%. Don't worry, you can retake the test to improve your score.</p>")}
                        <p style='margin-bottom: 0;'>Keep practicing to improve your performance.</p>
                    </div>
                    
                    <p style='margin-top: 20px;'>You can view your detailed analytics and retake tests anytime from your dashboard.</p>
                    
                    <p style='color: #666; font-size: 14px;'>If you have any questions or need support, please reach out to our team.</p>
                    
                    <br>
                    <p>Best regards,<br><strong>Intervyo Team</strong></p>
                </div>
            </body>
        </html>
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
