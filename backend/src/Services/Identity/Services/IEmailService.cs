using System.Threading.Tasks;

namespace IdentityService.Services;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    Task SendWelcomeEmailAsync(string to, string userName);
    Task SendPasswordResetEmailAsync(string to, string resetToken);
    Task SendOtpEmailAsync(string to, string otpCode);
}