using System.Threading.Tasks;

namespace IdentityService.Services;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    Task SendWelcomeEmailAsync(string to, string userName);
    Task SendPasswordResetEmailAsync(string to, string resetToken);
    Task SendOtpEmailAsync(string to, string otpCode);
    Task SendAccountDeletedEmailAsync(string to, string userName);
    Task SendAccountDeactivatedEmailAsync(string to, string userName);
    Task SendAccountReactivatedEmailAsync(string to, string userName);
}