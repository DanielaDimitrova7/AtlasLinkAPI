namespace AtlasLinkAPI.DTOs
{
    public class CommentDTO
    {
        public class CommentCreateDto
        {
            public int TripPostID { get; set; }
            public int UserID { get; set; }
            public string Content { get; set; } = string.Empty;
        }

        public class CommentReadDto
        {
            public int CommentID { get; set; }
            public int TripPostID { get; set; }
            public UserDTO.UserSummaryDto User { get; set; } = new();
            public string Content { get; set; } = string.Empty;
            public DateTime CreatedAtUtc { get; set; }
        }
    }
}
