using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.DTOs;
using AtlasLinkAPI.Mapping;
using AtlasLinkAPI.Models;
using static AtlasLinkAPI.DTOs.CommentDTO;

namespace AtlasLinkAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CommentController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CommentController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("trip/{tripId}")]
        public async Task<ActionResult<IEnumerable<CommentReadDto>>> GetCommentsForTrip(int tripId)
        {
            var comments = await _context.Comments
                .AsNoTracking()
                .Where(c => c.TripPostID == tripId)
                .Include(c => c.User)
                .OrderByDescending(c => c.CreatedAtUtc)
                .ToListAsync();

            return Ok(comments.Select(TripMapper.ToCommentReadDto));
        }

        [HttpPost]
        public async Task<ActionResult<CommentReadDto>> CreateComment(CommentCreateDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == dto.UserID);
            if (user == null) return BadRequest("User not found.");

            var trip = await _context.TripPosts.FirstOrDefaultAsync(t => t.TripPostID == dto.TripPostID);
            if (trip == null) return BadRequest("Trip not found.");

            if (trip.ModerationStatus != ModerationStatus.Approved)
                return BadRequest("Trip is not published yet.");

            if (string.IsNullOrWhiteSpace(dto.Content))
                return BadRequest("Content is required.");

            var comment = new Comment
            {
                TripPostID = dto.TripPostID,
                UserID = dto.UserID,
                Content = dto.Content.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();

            // Reload with user for DTO
            var created = await _context.Comments
                .AsNoTracking()
                .Include(c => c.User)
                .FirstAsync(c => c.CommentID == comment.CommentID);

            return Ok(TripMapper.ToCommentReadDto(created));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteComment(int id, [FromQuery] int requesterUserId)
        {
            var comment = await _context.Comments.FindAsync(id);
            if (comment == null) return NotFound();

            var requester = await _context.Users.FindAsync(requesterUserId);
            if (requester == null) return BadRequest("Requester user not found.");

            var isOwner = comment.UserID == requesterUserId;
            var isAdmin = requester.Role == UserRole.Admin;

            if (!isOwner && !isAdmin)
                return Forbid();

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
