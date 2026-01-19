namespace AtlasLinkAPI.DTOs
{
    public class VisitedPlaceDTO
    {
        public class VisitedPlaceCreateDto
        {
            public int PlaceId { get; set; }
            public string Name { get; set; } = string.Empty;
            public double Lat { get; set; }
            public double Lng { get; set; }
            public DateTime? VisitedAtUtc { get; set; }
        }

        public class VisitedPlaceReadDto
        {
            public int VisitedPlaceID { get; set; }
            public int TripPostID { get; set; }
            public int PlaceId { get; set; } 
            public string Name { get; set; } = string.Empty;
            public double Lat { get; set; }
            public double Lng { get; set; }
            public DateTime VisitedAtUtc { get; set; }
        }
    }
}
