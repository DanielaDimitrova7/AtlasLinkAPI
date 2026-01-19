namespace AtlasLinkAPI.Models
{
    public class TripPost
    {
        public int TripPostID { get; set; }

        public int OwnerUserID { get; set; }
        public User? Owner { get; set; }

        public string Title { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// A single image url used in the feed.
        /// </summary>
        public string CoverImageUrl { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Moderation status for publishing in the public feed.
        /// New posts start as Pending and must be approved by an Admin.
        /// </summary>
        public ModerationStatus ModerationStatus { get; set; } = ModerationStatus.Pending;

        public DateTime? ModeratedAtUtc { get; set; }
        public int? ModeratedByUserID { get; set; }

        /// <summary>
        /// Optional note (e.g. rejection reason).
        /// </summary>
        public string? ModerationNote { get; set; }

        public TripStatus Status { get; set; } = TripStatus.Planned;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAtUtc { get; set; }

        // Navigation
        public List<TripImage> Images { get; set; } = new();
        public List<TripInterest> InterestedUsers { get; set; } = new();
        public List<VisitedPlace> VisitedPlaces { get; set; } = new();
        public List<Comment> Comments { get; set; } = new();
    }

    public enum TripStatus
    {
        Planned,
        Completed,
        Cancelled
    }

    public enum ModerationStatus
    {
        Pending,
        Approved,
        Rejected
    }
}
