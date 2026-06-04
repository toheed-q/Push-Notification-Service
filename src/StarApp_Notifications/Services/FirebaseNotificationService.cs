




using StarApp_Notifications.DTOs;
using FirebaseAdmin.Messaging;
using Microsoft.Data.SqlClient;
using System.Data;

namespace StarApp_Notifications.Services
{
    public class FirebaseNotificationService : INotificationService
    {
        private readonly string _connectionString;
        private readonly ILogger<FirebaseNotificationService> _logger;

        public FirebaseNotificationService(
            IConfiguration configuration,
            ILogger<FirebaseNotificationService> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection is not configured");
            _logger = logger;
        }

        public async Task<SendNotificationResponse> SendToUserAsync(
            SendNotificationRequest request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Step 1: Get FCM token from database
                var fcmToken = await GetFcmTokenAsync(request.UserId, cancellationToken);

                if (string.IsNullOrWhiteSpace(fcmToken))
                {
                    _logger.LogWarning(
                        "Cannot send notification to UserId: {UserId} - FCM token not found or empty",
                        request.UserId);

                    return new SendNotificationResponse
                    {
                        Success = false,
                        Message = "User FCM token not found. User may not have logged in or enabled notifications.",
                        FirebaseMessageId = null
                    };
                }

                // Step 2: Build Firebase message
                var message = BuildFirebaseMessage(request, fcmToken);

                // Step 3: Send notification via Firebase Admin SDK
                var messageId = await FirebaseMessaging.DefaultInstance.SendAsync(message, cancellationToken);

                _logger.LogInformation(
                    "Notification sent successfully to UserId: {UserId}, MessageId: {MessageId}, Type: {Type}",
                    request.UserId, messageId, request.Type);

                return new SendNotificationResponse
                {
                    Success = true,
                    Message = "Notification sent successfully",
                    FirebaseMessageId = messageId
                };
            }
            catch (FirebaseMessagingException ex)
            {
                _logger.LogError(ex,
                    "Firebase error while sending notification to UserId: {UserId}, ErrorCode: {ErrorCode}",
                    request.UserId, ex.MessagingErrorCode);

                return new SendNotificationResponse
                {
                    Success = false,
                    Message = "Failed to send notification via Firebase. The token may be invalid or expired.",
                    FirebaseMessageId = null
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Unexpected error while sending notification to UserId: {UserId}",
                    request.UserId);

                throw;
            }
        }

        private async Task<string?> GetFcmTokenAsync(int userId, CancellationToken cancellationToken)
        {
            try
            {
                await using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(cancellationToken);

                const string query = "SELECT FcmToken FROM User_tbl WHERE Id = @UserId";

                await using var command = new SqlCommand(query, connection);
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

                var result = await command.ExecuteScalarAsync(cancellationToken);

                if (result == null || result == DBNull.Value)
                {
                    _logger.LogWarning("No FCM token found for UserId: {UserId}", userId);
                    return null;
                }

                var token = result.ToString();

                if (string.IsNullOrWhiteSpace(token))
                {
                    _logger.LogWarning("Empty FCM token found for UserId: {UserId}", userId);
                    return null;
                }

                return token;
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Database error while retrieving FCM token for UserId: {UserId}", userId);
                throw;
            }
        }

        public async Task<BroadcastNotificationResponse> BroadcastToAllAsync(
            BroadcastNotificationRequest request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Step 1: Get all FCM tokens from DB
                var tokens = await GetAllFcmTokensAsync(cancellationToken);

                if (tokens.Count == 0)
                {
                    _logger.LogWarning("Broadcast attempted but no FCM tokens found in database");
                    return new BroadcastNotificationResponse
                    {
                        Success = false,
                        Message = "No users found with FCM tokens",
                        TotalUsers = 0
                    };
                }

                _logger.LogInformation("Starting broadcast to {TotalUsers} users", tokens.Count);

                int successCount = 0;
                int failedCount = 0;

                // Step 2: Send to all users in batches of 100
                var batches = tokens.Chunk(100);

                foreach (var batch in batches)
                {
                    var tasks = batch.Select(async token =>
                    {
                        try
                        {
                            var message = BuildBroadcastMessage(request, token);
                            await FirebaseMessaging.DefaultInstance.SendAsync(message, cancellationToken);
                            Interlocked.Increment(ref successCount);
                        }
                        catch (FirebaseMessagingException ex)
                        {
                            _logger.LogWarning("Firebase error for token: {ErrorCode}", ex.MessagingErrorCode);
                            Interlocked.Increment(ref failedCount);
                        }
                    });

                    await Task.WhenAll(tasks);
                }

                _logger.LogInformation(
                    "Broadcast completed. Success: {SuccessCount}, Failed: {FailedCount}, Total: {Total}",
                    successCount, failedCount, tokens.Count);

                return new BroadcastNotificationResponse
                {
                    Success = true,
                    Message = $"Broadcast completed. {successCount} sent, {failedCount} failed.",
                    TotalUsers = tokens.Count,
                    SuccessCount = successCount,
                    FailedCount = failedCount
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during broadcast");
                throw;
            }
        }

        private async Task<List<string>> GetAllFcmTokensAsync(CancellationToken cancellationToken)
        {
            var tokens = new List<string>();

            try
            {
                await using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(cancellationToken);

                const string query = "SELECT FcmToken FROM User_tbl WHERE FcmToken IS NOT NULL AND FcmToken != ''";

                await using var command = new SqlCommand(query, connection);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);

                while (await reader.ReadAsync(cancellationToken))
                {
                    var token = reader.GetString(0);
                    if (!string.IsNullOrWhiteSpace(token))
                        tokens.Add(token);
                }

                _logger.LogInformation("Retrieved {Count} FCM tokens for broadcast", tokens.Count);
                return tokens;
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Database error while fetching all FCM tokens");
                throw;
            }
        }

        private static Message BuildBroadcastMessage(BroadcastNotificationRequest request, string fcmToken)
        {
            var data = new Dictionary<string, string>
            {
                { "type", request.Type },
                { "screen", "announcements" }
            };

            if (request.Data != null)
            {
                foreach (var kvp in request.Data)
                    data[kvp.Key] = kvp.Value;
            }

            return new Message
            {
                Token = fcmToken,
                Notification = new Notification
                {
                    Title = request.Title,
                    Body = request.Body,
                    ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl
                },
                Data = data,
                Android = new AndroidConfig
                {
                    Priority = Priority.High,
                    Notification = new AndroidNotification
                    {
                        Sound = "default",
                        ChannelId = "starapp_notifications"
                    }
                },
                Apns = new ApnsConfig
                {
                    Aps = new Aps
                    {
                        Sound = "default",
                        Badge = 1
                    }
                }
            };
        }

        private static Message BuildFirebaseMessage(SendNotificationRequest request, string fcmToken)
        {
            var notificationData = new Dictionary<string, string>
            {
                { "type", request.Type },
                { "referenceId", request.ReferenceId },
                { "userId", request.UserId.ToString() }
            };

            if (!string.IsNullOrWhiteSpace(request.ImageUrl))
            {
                notificationData["imageUrl"] = request.ImageUrl;
            }

            // Merge custom data if provided
            if (request.Data != null)
            {
                foreach (var kvp in request.Data)
                {
                    notificationData[kvp.Key] = kvp.Value;
                }
            }

            var message = new Message
            {
                Token = fcmToken,
                Notification = new Notification
                {
                    Title = request.Title,
                    Body = request.Body,
                    ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl
                },
                Data = notificationData,
                Android = new AndroidConfig
                {
                    Priority = Priority.High,
                    Notification = new AndroidNotification
                    {
                        Sound = "default",
                        ChannelId = "starapp_notifications"
                    }
                },
                Apns = new ApnsConfig
                {
                    Aps = new Aps
                    {
                        Sound = "default",
                        Badge = 1
                    }
                }
            };

            return message;
        }
    }
}
