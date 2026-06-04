using Microsoft.Data.SqlClient;
using StarApp_Notifications.DTOs;
using System.Data;

namespace StarApp_Notifications.Services
{
    public class FcmTokenService : IFcmTokenService
    {
        private readonly string _connectionString;
        private readonly ILogger<FcmTokenService> _logger;

        public FcmTokenService(IConfiguration configuration, ILogger<FcmTokenService> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection is not configured");
            _logger = logger;
        }

        public async Task<UpdateFcmTokenResponse> UpdateTokenAsync(
            int userId, 
            string fcmToken, 
            CancellationToken cancellationToken = default)
        {
            try
            {
                await using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(cancellationToken);

                // First check if user exists
                const string checkQuery = "SELECT COUNT(1) FROM User_tbl WHERE Id = @UserId";
                await using var checkCommand = new SqlCommand(checkQuery, connection);
                checkCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

                var userExists = (int)await checkCommand.ExecuteScalarAsync(cancellationToken) > 0;

                if (!userExists)
                {
                    _logger.LogWarning("User with Id {UserId} does not exist", userId);
                    return new UpdateFcmTokenResponse
                    {
                        Success = false,
                        Message = $"User with Id {userId} not found"
                    };
                }

                // Update FCM token
                const string updateQuery = "UPDATE User_tbl SET FcmToken = @FcmToken WHERE Id = @UserId";
                await using var updateCommand = new SqlCommand(updateQuery, connection);
                updateCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                updateCommand.Parameters.Add("@FcmToken", SqlDbType.NVarChar, 500).Value = fcmToken;

                var rowsAffected = await updateCommand.ExecuteNonQueryAsync(cancellationToken);

                if (rowsAffected > 0)
                {
                    _logger.LogInformation("FCM token updated successfully for UserId: {UserId}", userId);
                    return new UpdateFcmTokenResponse
                    {
                        Success = true,
                        Message = "FCM token updated successfully"
                    };
                }

                _logger.LogError("Failed to update FCM token for UserId: {UserId}", userId);
                return new UpdateFcmTokenResponse
                {
                    Success = false,
                    Message = "Failed to update FCM token"
                };
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Database error while updating FCM token for UserId: {UserId}", userId);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while updating FCM token for UserId: {UserId}", userId);
                throw;
            }
        }
    }
}
