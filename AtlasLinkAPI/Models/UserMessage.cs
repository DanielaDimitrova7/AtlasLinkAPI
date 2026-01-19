namespace AtlasLinkAPI.Models
{
    /// <summary>
    /// In-app message (can later be connected to real email sending).
    /// </summary>
    public class UserMessage
    {
        public int UserMessageID { get; set; }

        public int FromUserID { get; set; }
        public User? FromUser { get; set; }

        public int ToUserID { get; set; }
        public User? ToUser { get; set; }

        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
        public bool IsRead { get; set; } = false;
    }
}
