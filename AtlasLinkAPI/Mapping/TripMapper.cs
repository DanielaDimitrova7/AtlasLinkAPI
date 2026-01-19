using AtlasLinkAPI.DTOs;
using AtlasLinkAPI.Models;

namespace AtlasLinkAPI.Mapping
{
    public static class TripMapper
    {
        public static TripDTO.TripFeedItemDto ToFeedItemDto(TripPost t)
        {
            var owner = t.Owner ?? new User { UserID = t.OwnerUserID, UserName = "", DisplayName = "" };

            return new TripDTO.TripFeedItemDto
            {
                TripPostID = t.TripPostID,
                Title = t.Title,
                StartDate = t.StartDate,
                EndDate = t.EndDate,
                CoverImageUrl = t.CoverImageUrl,
                ModerationStatus = t.ModerationStatus,
                Status = t.Status,
                CreatedAtUtc = t.CreatedAtUtc,
                Owner = ToUserSummary(owner),
                InterestedCount = t.InterestedUsers?.Count ?? 0,
                CommentCount = t.Comments?.Count ?? 0
            };
        }

        public static TripDTO.TripDetailsDto ToDetailsDto(TripPost t)
        {
            var owner = t.Owner ?? new User { UserID = t.OwnerUserID, UserName = "", DisplayName = "" };

            return new TripDTO.TripDetailsDto
            {
                TripPostID = t.TripPostID,
                Title = t.Title,
                StartDate = t.StartDate,
                EndDate = t.EndDate,
                CoverImageUrl = t.CoverImageUrl,
                Description = t.Description,
                ModerationStatus = t.ModerationStatus,
                ModeratedAtUtc = t.ModeratedAtUtc,
                ModeratedByUserID = t.ModeratedByUserID,
                ModerationNote = t.ModerationNote,
                Status = t.Status,
                CreatedAtUtc = t.CreatedAtUtc,
                CompletedAtUtc = t.CompletedAtUtc,
                Owner = ToUserSummary(owner),
                Images = (t.Images ?? new()).OrderBy(i => i.SortOrder).ThenBy(i => i.TripImageID)
                    .Select(i => new TripDTO.TripImageReadDto { TripImageID = i.TripImageID, Url = i.Url, SortOrder = i.SortOrder })
                    .ToList(),
                InterestedUsers = (t.InterestedUsers ?? new())
                    .Where(x => x.User != null)
                    .Select(x => ToUserSummary(x.User!))
                    .ToList(),
                Comments = (t.Comments ?? new())
                    .OrderByDescending(c => c.CreatedAtUtc)
                    .Select(ToCommentReadDto)
                    .ToList(),
                VisitedPlaces = (t.VisitedPlaces ?? new())
                    .OrderByDescending(v => v.VisitedAtUtc)
                    .Select(ToVisitedPlaceReadDto)
                    .ToList()
            };
        }

        public static UserDTO.UserSummaryDto ToUserSummary(User u) => new()
        {
            UserID = u.UserID,
            UserName = u.UserName,
            DisplayName = u.DisplayName
        };

        public static CommentDTO.CommentReadDto ToCommentReadDto(Comment c)
        {
            var user = c.User ?? new User { UserID = c.UserID, UserName = "", DisplayName = "" };
            return new CommentDTO.CommentReadDto
            {
                CommentID = c.CommentID,
                TripPostID = c.TripPostID,
                User = ToUserSummary(user),
                Content = c.Content,
                CreatedAtUtc = c.CreatedAtUtc
            };
        }

        public static VisitedPlaceDTO.VisitedPlaceReadDto ToVisitedPlaceReadDto(VisitedPlace v) => new()
        {
            VisitedPlaceID = v.VisitedPlaceID,
            TripPostID = v.TripPostID,
            PlaceId = v.PlaceId, 
            Name = v.Name,
            Lat = v.Lat,
            Lng = v.Lng,
            VisitedAtUtc = v.VisitedAtUtc
        };
    }
}
