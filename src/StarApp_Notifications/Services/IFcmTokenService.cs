using StarApp_Notifications.DTOs;

namespace StarApp_Notifications.Services
{
    public interface IFcmTokenService
    {
        Task<UpdateFcmTokenResponse> UpdateTokenAsync(int userId, string fcmToken, CancellationToken cancellationToken = default);
    }
}
