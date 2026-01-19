using AtlasLinkAPI.Models;

namespace AtlasLinkAPI.DTOs
{
    public class UserDTO
    {
        public class UserCreateDto
        {
            public string UserName { get; set; } = string.Empty;
            public string DisplayName { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Bio { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        public class UserLoginDto
        {
            public string UserName { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        public class UserReadDto
        {
            public int UserID { get; set; }
            public string UserName { get; set; } = string.Empty;
            public string DisplayName { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Bio { get; set; } = string.Empty;
            public UserRole Role { get; set; }
        }

        public class UserSummaryDto
        {
            public int UserID { get; set; }
            public string DisplayName { get; set; } = string.Empty;
            public string UserName { get; set; } = string.Empty;
        }

        public class UserProfileDto
        {
            public UserReadDto User { get; set; } = new();
            public List<TripDTO.TripFeedItemDto> MyTrips { get; set; } = new();
            public List<TripDTO.TripFeedItemDto> InterestedTrips { get; set; } = new();
            public List<VisitedPlaceDTO.VisitedPlaceReadDto> MyVisitedPlaces { get; set; } = new();
        }
    }
}
