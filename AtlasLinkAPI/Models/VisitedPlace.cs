namespace AtlasLinkAPI.Models
{
    public class VisitedPlace
    {
        public int VisitedPlaceID { get; set; }

        public int TripPostID { get; set; }
        public TripPost? TripPost { get; set; }

        // Useful for Google Maps / Places integrations
        public int PlaceId { get; set; }
        public string Name { get; set; } = string.Empty;
        public double Lat { get; set; }
        public double Lng { get; set; }

        public DateTime VisitedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
