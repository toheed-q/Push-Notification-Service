using Microsoft.AspNetCore.Mvc;
using StarApp_Notifications.DTOs;
using StarApp_Notifications.Services;

namespace StarApp_Notifications.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;
        private readonly IFcmTokenService _fcmTokenService;
        private readonly string _validApiKey;
        private readonly ILogger<NotificationsController> _logger;

        public NotificationsController(
            INotificationService notificationService,
            IFcmTokenService fcmTokenService,
            IConfiguration configuration,
            ILogger<NotificationsController> logger)
        {
            _notificationService = notificationService;
            _fcmTokenService = fcmTokenService;
            _validApiKey = configuration["InternalApiKey"] ?? throw new InvalidOperationException("InternalApiKey is not configured");
            _logger = logger;
        }

        [HttpPost("send-to-user")]
        public async Task<ActionResult<SendNotificationResponse>> SendToUser(
            [FromBody] SendNotificationRequest request,
            CancellationToken cancellationToken)
        {
            // Step 1: Validate API key
            var apiKey = Request.Headers["X-Internal-Key"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(apiKey) || !string.Equals(apiKey, _validApiKey, StringComparison.Ordinal))
            {
                _logger.LogWarning("Unauthorized notification request attempt for UserId: {UserId}", request?.UserId);

                return Unauthorized(new SendNotificationResponse
                {
                    Success = false,
                    Message = "Unauthorized. Invalid or missing X-Internal-Key header.",
                    FirebaseMessageId = null
                });
            }

            // Step 2: Validate request model (already done by [ApiController] attribute)
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid notification request received: {ValidationErrors}",
                    string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

                return BadRequest(new SendNotificationResponse
                {
                    Success = false,
                    Message = "Invalid request. " + string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                    FirebaseMessageId = null
                });
            }

            // Step 3: Call service
            _logger.LogInformation("Processing notification request for UserId: {UserId}, Type: {Type}",
                request.UserId, request.Type);

            var response = await _notificationService.SendToUserAsync(request, cancellationToken);

            // Step 4: Return response
            if (response.Success)
            {
                return Ok(response);
            }

            return BadRequest(response);
        }

        [HttpPost("update-fcm-token")]
        public async Task<ActionResult<UpdateFcmTokenResponse>> UpdateFcmToken(
            [FromBody] UpdateFcmTokenRequest request,
            CancellationToken cancellationToken)
        {
            var apiKey = Request.Headers["X-Internal-Key"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(apiKey) || !string.Equals(apiKey, _validApiKey, StringComparison.Ordinal))
            {
                _logger.LogWarning("Unauthorized FCM token update attempt for UserId: {UserId}", request?.UserId);
                return Unauthorized(new UpdateFcmTokenResponse
                {
                    Success = false,
                    Message = "Unauthorized. Invalid or missing X-Internal-Key header."
                });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new UpdateFcmTokenResponse
                {
                    Success = false,
                    Message = string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))
                });
            }

            _logger.LogInformation("FCM token update request for UserId: {UserId}", request.UserId);

            var response = await _fcmTokenService.UpdateTokenAsync(request.UserId, request.FcmToken, cancellationToken);

            return response.Success ? Ok(response) : BadRequest(response);
        }

        [HttpPost("broadcast")]
        public async Task<ActionResult<BroadcastNotificationResponse>> Broadcast(
            [FromBody] BroadcastNotificationRequest request,
            CancellationToken cancellationToken)
        {
            var apiKey = Request.Headers["X-Internal-Key"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(apiKey) || !string.Equals(apiKey, _validApiKey, StringComparison.Ordinal))
            {
                _logger.LogWarning("Unauthorized broadcast attempt");
                return Unauthorized(new BroadcastNotificationResponse
                {
                    Success = false,
                    Message = "Unauthorized. Invalid or missing X-Internal-Key header."
                });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new BroadcastNotificationResponse
                {
                    Success = false,
                    Message = string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))
                });
            }

            _logger.LogInformation("Admin broadcast request received. Title: {Title}", request.Title);

            var response = await _notificationService.BroadcastToAllAsync(request, cancellationToken);

            return response.Success ? Ok(response) : BadRequest(response);
        }
    }
}
