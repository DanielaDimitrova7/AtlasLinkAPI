namespace AtlasLinkAPI.Models
{
    public class User
    {
        public int UserID { get; set; }
        public UserRole Role { get; set; } = UserRole.User;

        public string UserName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;

        public byte[] PasswordHash { get; set; } = Array.Empty<byte>();

        // Navigation
        public List<TripPost> TripPosts { get; set; } = new();
        public List<TripInterest> Interests { get; set; } = new();
        public List<Comment> Comments { get; set; } = new();
        public List<UserMessage> SentMessages { get; set; } = new();
        public List<UserMessage> ReceivedMessages { get; set; } = new();
    }

    public enum UserRole
    {
        User,
        Admin
    }
}
