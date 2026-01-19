using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.Mapping;
using AtlasLinkAPI.Models;
using static AtlasLinkAPI.DTOs.TripDTO;

namespace AtlasLinkAPI.Controllers
{
    /// <summary>
    /// Simple moderation endpoints.
    ///
    /// NOTE: This template does not implement JWT yet. For now, the admin is
    /// provided via adminUserId and validated against the Users table.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        private async Task<ActionResult?> EnsureAdmin(int adminUserId)
        {
            var admin = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == adminUserId);
            if (admin == null) return BadRequest("Admin user not found.");
            if (admin.Role != UserRole.Admin) return Forbid();
            return null;
        }

        /// <summary>
        /// Lists pending trip posts waiting for approval.
        /// </summary>
        [HttpGet("trips/pending")]
        public async Task<ActionResult> GetPendingTrips([FromQuery] int adminUserId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var guard = await EnsureAdmin(adminUserId);
            if (guard != null) return guard;

            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var items = await _context.TripPosts
                .AsNoTracking()
                .Where(t => t.ModerationStatus == ModerationStatus.Pending)
                .Include(t => t.Owner)
                .Include(t => t.InterestedUsers)
                .Include(t => t.Comments)
                .OrderByDescending(t => t.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(items.Select(TripMapper.ToFeedItemDto));
        }

        /// <summary>
        /// Approve / reject a trip post.
        /// </summary>
        [HttpPost("trips/{tripId}/moderate")]
        public async Task<ActionResult> ModerateTrip(int tripId, ModerateTripDto dto)
        {
            var guard = await EnsureAdmin(dto.AdminUserID);
            if (guard != null) return guard;

            if (dto.ModerationStatus != ModerationStatus.Approved && dto.ModerationStatus != ModerationStatus.Rejected)
                return BadRequest("ModerationStatus must be Approved or Rejected.");

            var trip = await _context.TripPosts
                .Include(t => t.Owner)
                .FirstOrDefaultAsync(t => t.TripPostID == tripId);

            if (trip == null) return NotFound();

            trip.ModerationStatus = dto.ModerationStatus;
            trip.ModeratedAtUtc = DateTime.UtcNow;
            trip.ModeratedByUserID = dto.AdminUserID;
            trip.ModerationNote = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();

            await _context.SaveChangesAsync();

            return Ok(new
            {
                trip.TripPostID,
                trip.ModerationStatus,
                trip.ModeratedAtUtc,
                trip.ModeratedByUserID,
                trip.ModerationNote
            });
        }

        /// <summary>
        /// Admin delete a comment (e.g. inappropriate content).
        /// </summary>
        [HttpDelete("comments/{commentId}")]
        public async Task<IActionResult> DeleteCommentAsAdmin(int commentId, [FromQuery] int adminUserId)
        {
            var guard = await EnsureAdmin(adminUserId);
            if (guard != null) return guard;

            var comment = await _context.Comments.FirstOrDefaultAsync(c => c.CommentID == commentId);
            if (comment == null) return NotFound();

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
