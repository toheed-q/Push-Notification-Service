using Microsoft.AspNetCore.Mvc;
using StarApp_Notifications.DTOs;
using StarApp_Notifications.Services;

namespace StarApp_Notifications.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DeviceController : ControllerBase
    {
        private readonly IFcmTokenService _fcmTokenService;
        private readonly ILogger<DeviceController> _logger;

        public DeviceController(IFcmTokenService fcmTokenService, ILogger<DeviceController> logger)
        {
            _fcmTokenService = fcmTokenService;
            _logger = logger;
        }

        [HttpPost("register-token")]
        public async Task<ActionResult<UpdateFcmTokenResponse>> RegisterToken(
            [FromBody] UpdateFcmTokenRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UpdateFcmTokenResponse
                {
                    Success = false,
                    Message = string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))
                });
            }

            _logger.LogInformation("FCM token registration request for UserId: {UserId}", request.UserId);

            var response = await _fcmTokenService.UpdateTokenAsync(request.UserId, request.FcmToken, cancellationToken);

            return response.Success ? Ok(response) : BadRequest(response);
        }
    }
}
