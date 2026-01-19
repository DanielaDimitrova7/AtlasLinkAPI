using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.DTOs;
using AtlasLinkAPI.Mapping;
using AtlasLinkAPI.Models;
using static AtlasLinkAPI.DTOs.TripDTO;

namespace AtlasLinkAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TripController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TripController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Public feed of planned trips (newest first). Simple pagination.
        /// </summary>
        [HttpGet("feed")]
        public async Task<ActionResult<IEnumerable<TripFeedItemDto>>> GetFeed([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var items = await _context.TripPosts
                .AsNoTracking()
                .Where(t => t.ModerationStatus == ModerationStatus.Approved)
                .Include(t => t.Owner)
                .Include(t => t.InterestedUsers)
                .Include(t => t.Comments)
                .OrderByDescending(t => t.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(items.Select(TripMapper.ToFeedItemDto));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TripDetailsDto>> GetTripDetails(int id, [FromQuery] int? viewerUserId = null)
        {
            var trip = await _context.TripPosts
                .AsNoTracking()
                .Include(t => t.Owner)
                .Include(t => t.Images)
                .Include(t => t.InterestedUsers).ThenInclude(i => i.User)
                .Include(t => t.Comments).ThenInclude(c => c.User)
                .Include(t => t.VisitedPlaces)
                .FirstOrDefaultAsync(t => t.TripPostID == id);

            if (trip == null) return NotFound();

            // Hide unapproved trips from public access.
            if (trip.ModerationStatus != ModerationStatus.Approved)
            {
                if (viewerUserId == null) return NotFound();
                var viewer = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == viewerUserId);
                if (viewer == null) return NotFound();

                var isOwner = viewer.UserID == trip.OwnerUserID;
                var isAdmin = viewer.Role == UserRole.Admin;
                if (!isOwner && !isAdmin) return NotFound();
            }

            return Ok(TripMapper.ToDetailsDto(trip));
        }

        [HttpPost]
        public async Task<ActionResult<TripDetailsDto>> CreateTrip(TripCreateDto dto)
        {
            var owner = await _context.Users.FirstOrDefaultAsync(u => u.UserID == dto.OwnerUserID);
            if (owner == null) return BadRequest("OwnerUserID is invalid.");

            var trip = new TripPost
            {
                OwnerUserID = dto.OwnerUserID,
                Title = dto.Title?.Trim() ?? string.Empty,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                CoverImageUrl = dto.CoverImageUrl?.Trim() ?? string.Empty,
                Description = dto.Description?.Trim() ?? string.Empty,
                // Admin-created posts can be auto-approved; everyone else goes to Pending.
                ModerationStatus = owner.Role == UserRole.Admin ? ModerationStatus.Approved : ModerationStatus.Pending,
                ModeratedAtUtc = owner.Role == UserRole.Admin ? DateTime.UtcNow : null,
                ModeratedByUserID = owner.Role == UserRole.Admin ? owner.UserID : null,
                Status = TripStatus.Planned,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.TripPosts.Add(trip);
            await _context.SaveChangesAsync();

            // Images (optional)
            if (dto.ImageUrls != null)
            {
                int i = 0;
                foreach (var url in dto.ImageUrls.Where(x => !string.IsNullOrWhiteSpace(x)))
                {
                    _context.TripImages.Add(new TripImage { TripPostID = trip.TripPostID, Url = url.Trim(), SortOrder = i++ });
                }
                await _context.SaveChangesAsync();
            }

            // Return details
            var created = await _context.TripPosts
                .AsNoTracking()
                .Include(t => t.Owner)
                .Include(t => t.Images)
                .Include(t => t.InterestedUsers).ThenInclude(i => i.User)
                .Include(t => t.Comments).ThenInclude(c => c.User)
                .Include(t => t.VisitedPlaces)
                .FirstAsync(t => t.TripPostID == trip.TripPostID);

            return Ok(TripMapper.ToDetailsDto(created));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<TripDetailsDto>> UpdateTrip(int id, TripUpdateDto dto)
        {
            var trip = await _context.TripPosts.FirstOrDefaultAsync(t => t.TripPostID == id);
            if (trip == null) return NotFound();

            trip.Title = dto.Title?.Trim() ?? trip.Title;
            trip.StartDate = dto.StartDate;
            trip.EndDate = dto.EndDate;
            trip.CoverImageUrl = dto.CoverImageUrl?.Trim() ?? trip.CoverImageUrl;
            trip.Description = dto.Description?.Trim() ?? trip.Description;
            trip.Status = dto.Status;

            if (trip.Status == TripStatus.Completed && trip.CompletedAtUtc == null)
                trip.CompletedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var updated = await _context.TripPosts
                .AsNoTracking()
                .Include(t => t.Owner)
                .Include(t => t.Images)
                .Include(t => t.InterestedUsers).ThenInclude(i => i.User)
                .Include(t => t.Comments).ThenInclude(c => c.User)
                .Include(t => t.VisitedPlaces)
                .FirstAsync(t => t.TripPostID == id);

            return Ok(TripMapper.ToDetailsDto(updated));
        }

        [HttpPost("{id}/images")]
        public async Task<ActionResult> AddImages(int id, AddImagesDto dto)
        {
            var trip = await _context.TripPosts.FirstOrDefaultAsync(t => t.TripPostID == id);
            if (trip == null) return NotFound();

            var existingMax = await _context.TripImages.Where(i => i.TripPostID == id).MaxAsync(i => (int?)i.SortOrder) ?? -1;
            var sort = existingMax + 1;

            foreach (var url in dto.ImageUrls.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                _context.TripImages.Add(new TripImage { TripPostID = id, Url = url.Trim(), SortOrder = sort++ });
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("{tripId}/interest/{userId}")]
        public async Task<IActionResult> MarkInterested(int tripId, int userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == userId);
            if (user == null) return BadRequest("User not found.");

            var trip = await _context.TripPosts.FirstOrDefaultAsync(t => t.TripPostID == tripId);
            if (trip == null) return NotFound();

            if (trip.ModerationStatus != ModerationStatus.Approved)
                return BadRequest("Trip is not published yet.");

            var already = await _context.TripInterests.AnyAsync(x => x.UserID == userId && x.TripPostID == tripId);
            if (already) return NoContent();

            _context.TripInterests.Add(new TripInterest { UserID = userId, TripPostID = tripId, CreatedAtUtc = DateTime.UtcNow });
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{tripId}/interest/{userId}")]
        public async Task<IActionResult> UnmarkInterested(int tripId, int userId)
        {
            var interest = await _context.TripInterests.FirstOrDefaultAsync(x => x.UserID == userId && x.TripPostID == tripId);
            if (interest == null) return NoContent();

            _context.TripInterests.Remove(interest);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>
        /// Marks the trip as Completed and stores visited places (for map rendering later).
        /// </summary>
        [HttpPost("{tripId}/complete")]
        public async Task<ActionResult> CompleteTrip(int tripId, CompleteTripDto dto)
        {
            var trip = await _context.TripPosts.FirstOrDefaultAsync(t => t.TripPostID == tripId);
            if (trip == null) return NotFound();

            trip.Status = TripStatus.Completed;
            trip.CompletedAtUtc ??= DateTime.UtcNow;

            // Replace visited places (simple approach)
            var existing = _context.VisitedPlaces.Where(v => v.TripPostID == tripId);
            _context.VisitedPlaces.RemoveRange(existing);

            if (dto.VisitedPlaces != null)
            {
                foreach (var p in dto.VisitedPlaces)
                {
                    _context.VisitedPlaces.Add(new VisitedPlace
                    {
                        TripPostID = tripId,
                        PlaceId = p.PlaceId, 
                        Name = p.Name?.Trim() ?? string.Empty,
                        Lat = p.Lat,
                        Lng = p.Lng,
                        VisitedAtUtc = p.VisitedAtUtc ?? DateTime.UtcNow
                    });
                }
            }
        await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTrip(int id, [FromQuery] int requesterUserId)
        {
            var trip = await _context.TripPosts.FirstOrDefaultAsync(t => t.TripPostID == id);
            if (trip == null) return NotFound();

            var requester = await _context.Users.FirstOrDefaultAsync(u => u.UserID == requesterUserId);
            if (requester == null) return BadRequest("Requester not found.");

            var isOwner = requester.UserID == trip.OwnerUserID;
            var isAdmin = requester.Role == UserRole.Admin;
            if (!isOwner && !isAdmin) return Forbid();

            _context.TripPosts.Remove(trip);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
