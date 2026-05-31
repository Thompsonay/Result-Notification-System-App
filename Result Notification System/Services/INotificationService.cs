using System.Threading.Tasks;

namespace Result_Notification_System.Services
{
    /// <summary>
    /// Interface for notifying a parent about a result.
    /// </summary>
    public interface INotificationService
    {
        Task NotifyParentAsync(int resultId);
    }
}