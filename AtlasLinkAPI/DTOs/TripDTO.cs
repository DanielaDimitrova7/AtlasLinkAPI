using AtlasLinkAPI.Models;

namespace AtlasLinkAPI.DTOs
{
    public class TripDTO
    {
        public class TripCreateDto
        {
            public int OwnerUserID { get; set; }
            public string Title { get; set; } = string.Empty;
            public DateTime StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string CoverImageUrl { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public List<string> ImageUrls { get; set; } = new();
        }

        public class TripUpdateDto
        {
            public string Title { get; set; } = string.Empty;
            public DateTime StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string CoverImageUrl { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public TripStatus Status { get; set; } = TripStatus.Planned;
        }

        public class TripFeedItemDto
        {
            public int TripPostID { get; set; }
            public string Title { get; set; } = string.Empty;
            public DateTime StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string CoverImageUrl { get; set; } = string.Empty;
            public ModerationStatus ModerationStatus { get; set; }
            public TripStatus Status { get; set; }
            public DateTime CreatedAtUtc { get; set; }
            public UserDTO.UserSummaryDto Owner { get; set; } = new();
            public int InterestedCount { get; set; }
            public int CommentCount { get; set; }
        }

        public class TripDetailsDto
        {
            public int TripPostID { get; set; }
            public string Title { get; set; } = string.Empty;
            public DateTime StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string CoverImageUrl { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public ModerationStatus ModerationStatus { get; set; }
            public DateTime? ModeratedAtUtc { get; set; }
            public int? ModeratedByUserID { get; set; }
            public string? ModerationNote { get; set; }
            public TripStatus Status { get; set; }
            public DateTime CreatedAtUtc { get; set; }
            public DateTime? CompletedAtUtc { get; set; }

            public UserDTO.UserSummaryDto Owner { get; set; } = new();
            public List<TripImageReadDto> Images { get; set; } = new();
            public List<UserDTO.UserSummaryDto> InterestedUsers { get; set; } = new();
            public List<CommentDTO.CommentReadDto> Comments { get; set; } = new();
            public List<VisitedPlaceDTO.VisitedPlaceReadDto> VisitedPlaces { get; set; } = new();
        }

        public class TripImageReadDto
        {
            public int TripImageID { get; set; }
            public string Url { get; set; } = string.Empty;
            public int SortOrder { get; set; }
        }

        public class AddImagesDto
        {
            public List<string> ImageUrls { get; set; } = new();
        }

        public class CompleteTripDto
        {
            public List<VisitedPlaceDTO.VisitedPlaceCreateDto> VisitedPlaces { get; set; } = new();
        }

        public class ModerateTripDto
        {
            public int AdminUserID { get; set; }
            public ModerationStatus ModerationStatus { get; set; }
            public string? Note { get; set; }
        }
    }
}
