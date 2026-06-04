namespace StarApp_Notifications.DTOs
{
    public class SendNotificationResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? FirebaseMessageId { get; set; }
    }
}
