using System.ComponentModel.DataAnnotations;

namespace StarApp_Notifications.DTOs
{
    public class BroadcastNotificationRequest
    {
        [Required]
        [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(500, ErrorMessage = "Body cannot exceed 500 characters")]
        public string Body { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = "admin_broadcast";

        public string ImageUrl { get; set; } = string.Empty;

        public Dictionary<string, string>? Data { get; set; }
    }
}
