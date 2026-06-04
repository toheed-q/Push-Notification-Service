using System.ComponentModel.DataAnnotations;

namespace StarApp_Notifications.DTOs
{
    public class UpdateFcmTokenRequest
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "UserId must be greater than 0")]
        public int UserId { get; set; }

        [Required]
        [StringLength(500, MinimumLength = 10, ErrorMessage = "FCM token must be between 10 and 500 characters")]
        public string FcmToken { get; set; } = string.Empty;
    }
}
