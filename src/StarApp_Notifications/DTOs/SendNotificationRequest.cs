using System.ComponentModel.DataAnnotations;

namespace StarApp_Notifications.DTOs
{
    public class SendNotificationRequest
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "UserId must be greater than 0")]
        public int UserId { get; set; }

        [Required]
        [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(500, ErrorMessage = "Body cannot exceed 500 characters")]
        public string Body { get; set; } = string.Empty;

        [Required]
        [StringLength(50, ErrorMessage = "Type cannot exceed 50 characters")]
        public string Type { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "ReferenceId cannot exceed 100 characters")]
        public string ReferenceId { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "ImageUrl cannot exceed 500 characters")]
        public string ImageUrl { get; set; } = string.Empty;

        public Dictionary<string, string>? Data { get; set; }
    }
}
