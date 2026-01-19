namespace AtlasLinkAPI.Models
{
    public class Comment
    {
        public int CommentID { get; set; }

        public int TripPostID { get; set; }
        public TripPost? TripPost { get; set; }

        public int UserID { get; set; }
        public User? User { get; set; }

        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
