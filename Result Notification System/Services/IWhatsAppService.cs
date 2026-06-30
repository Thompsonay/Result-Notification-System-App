using System.Threading.Tasks;

namespace Result_Notification_System.Services
{
    /// <summary>
    /// Interface for sending WhatsApp messages via a pre-approved template.
    /// </summary>
    public interface IWhatsAppService
    {
        Task SendAsync(string to, Dictionary<string, string> templateData);
    }
}