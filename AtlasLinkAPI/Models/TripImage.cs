namespace AtlasLinkAPI.Models
{
    public class TripImage
    {
        public int TripImageID { get; set; }
        public int TripPostID { get; set; }
        public TripPost? TripPost { get; set; }

        public string Url { get; set; } = string.Empty;
        public int SortOrder { get; set; } = 0;
    }
}
