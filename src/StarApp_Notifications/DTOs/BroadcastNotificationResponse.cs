namespace StarApp_Notifications.DTOs
{
    public class BroadcastNotificationResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int TotalUsers { get; set; }
        public int SuccessCount { get; set; }
        public int FailedCount { get; set; }
    }
}
