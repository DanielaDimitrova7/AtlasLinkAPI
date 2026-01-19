namespace AtlasLinkAPI.DTOs
{
    public class MessageDTO
    {
        public class SendMessageDto
        {
            public int FromUserID { get; set; }
            public int ToUserID { get; set; }
            public string Subject { get; set; } = string.Empty;
            public string Body { get; set; } = string.Empty;
        }

        public class MessageReadDto
        {
            public int UserMessageID { get; set; }
            public UserDTO.UserSummaryDto FromUser { get; set; } = new();
            public UserDTO.UserSummaryDto ToUser { get; set; } = new();
            public string Subject { get; set; } = string.Empty;
            public string Body { get; set; } = string.Empty;
            public DateTime SentAtUtc { get; set; }
            public bool IsRead { get; set; }
        }
    }
}
