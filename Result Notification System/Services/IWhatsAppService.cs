using System.Threading.Tasks;

namespace Result_Notification_System.Services
{
    /// <summary>
    /// Interface for sending WhatsApp messages.
    /// </summary>
    public interface IWhatsAppService
    {
        Task SendAsync(string to, string message);
    }
}