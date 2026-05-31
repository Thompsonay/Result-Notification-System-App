using System.Threading.Tasks;

namespace Result_Notification_System.Services
{
    /// <summary>
    /// Interface for sending email messages.
    /// </summary>
    public interface IEmailService
    {
        Task SendAsync(string to, string subject, string body);
    }
}