using StarApp_Notifications.DTOs;

namespace StarApp_Notifications.Services
{
    public interface INotificationService
    {
        Task<SendNotificationResponse> SendToUserAsync(SendNotificationRequest request, CancellationToken cancellationToken = default);
        Task<BroadcastNotificationResponse> BroadcastToAllAsync(BroadcastNotificationRequest request, CancellationToken cancellationToken = default);
    }
}
