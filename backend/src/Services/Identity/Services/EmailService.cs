using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Threading.Tasks;

namespace IdentityService.Services;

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

        var bodyBuilder = new BodyBuilder { HtmlBody = body };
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
            await client.DisconnectAsync(true);
        }
    }

    public async Task SendWelcomeEmailAsync(string to, string userName)
    {
        var subject = "Welcome to Intervyo!";
        var body = $@"
        <h1>Welcome {userName}!</h1>
        <p>Thank you for joining Intervyo. Your account has been successfully created.</p>
        <p>You can now start practicing interviews and assessments.</p>
        <br>
        <p>Best regards,<br>Intervyo Team</p>
        ";
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendPasswordResetEmailAsync(string to, string resetToken)
    {
        var subject = "Password Reset Request";
        var body = $@"
        <h1>Password Reset</h1>
        <p>You requested a password reset. Use the following token to reset your password:</p>
        <p><strong>{resetToken}</strong></p>
        <p>This token will expire in 1 hour.</p>
        <br>
        <p>If you didn't request this, please ignore this email.</p>
        <br>
        <p>Best regards,<br>Intervyo Team</p>
        ";
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendOtpEmailAsync(string to, string otpCode)
    {
        var subject = "Password Reset OTP";
        var body = $@"
        <h1>Password Reset</h1>
        <p>You requested a password reset. Use the following OTP to reset your password:</p>
        <p><strong>{otpCode}</strong></p>
        <p>This OTP will expire in 10 minutes.</p>
        <br>
        <p>If you didn't request this, please ignore this email.</p>
        <br>
        <p>Best regards,<br>Intervyo Team</p>
        ";
        await SendEmailAsync(to, subject, body);
    }
    
    public async Task SendAccountDeletedEmailAsync(string to, string userName)
    {
        var subject = "Account Deleted - Intervyo";
        var body = $@"
        <h1>Account Deleted</h1>
        <p>Hi {userName},</p>
        <p>As requested, your Intervyo account has been permanently deleted. All your data has been removed from our systems.</p>
        <p>We're sorry to see you go! If this was a mistake, please reach out to our support team.</p>
        <br>
        <p>Best regards,<br>Intervyo Team</p>
        ";
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendAccountDeactivatedEmailAsync(string to, string userName)
    {
        var subject = "Account Deactivated - Intervyo";
        var body = $@"
        <h1>Account Deactivated</h1>
        <p>Hi {userName},</p>
        <p>Your Intervyo account has been deactivated by an administrator. You will no longer be able to log in or access your data.</p>
        <p>If you believe this is an error, please contact support.</p>
        <br>
        <p>Best regards,<br>Intervyo Team</p>
        ";
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendAccountReactivatedEmailAsync(string to, string userName)
    {
        var subject = "Account Reactivated - Intervyo";
        var body = $@"
        <h1>Welcome Back!</h1>
        <p>Hi {userName},</p>
        <p>Your Intervyo account has been reactivated. You can now log in and resume your practice.</p>
        <br>
        <p>Best regards,<br>Intervyo Team</p>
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