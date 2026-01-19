namespace AtlasLinkAPI.Models
{
    public class TripInterest
    {
        public int UserID { get; set; }
        public User? User { get; set; }

        public int TripPostID { get; set; }
        public TripPost? TripPost { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
