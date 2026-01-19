using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.DTOs;
using AtlasLinkAPI.Mapping;
using AtlasLinkAPI.Models;
using static AtlasLinkAPI.DTOs.MessageDTO;

namespace AtlasLinkAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MessageController : ControllerBase
    {
        private readonly AppDbContext _context;

        public MessageController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("inbox/{userId}")]
        public async Task<ActionResult<IEnumerable<MessageReadDto>>> GetInbox(int userId)
        {
            var msgs = await _context.Messages
                .AsNoTracking()
                .Where(m => m.ToUserID == userId)
                .Include(m => m.FromUser)
                .Include(m => m.ToUser)
                .OrderByDescending(m => m.SentAtUtc)
                .ToListAsync();

            return Ok(msgs.Select(ToReadDto));
        }

        [HttpGet("sent/{userId}")]
        public async Task<ActionResult<IEnumerable<MessageReadDto>>> GetSent(int userId)
        {
            var msgs = await _context.Messages
                .AsNoTracking()
                .Where(m => m.FromUserID == userId)
                .Include(m => m.FromUser)
                .Include(m => m.ToUser)
                .OrderByDescending(m => m.SentAtUtc)
                .ToListAsync();

            return Ok(msgs.Select(ToReadDto));
        }

        [HttpPost]
        public async Task<ActionResult<MessageReadDto>> SendMessage(SendMessageDto dto)
        {
            var from = await _context.Users.FirstOrDefaultAsync(u => u.UserID == dto.FromUserID);
            var to = await _context.Users.FirstOrDefaultAsync(u => u.UserID == dto.ToUserID);
            if (from == null || to == null) return BadRequest("Invalid from/to user.");

            var msg = new UserMessage
            {
                FromUserID = dto.FromUserID,
                ToUserID = dto.ToUserID,
                Subject = dto.Subject?.Trim() ?? string.Empty,
                Body = dto.Body?.Trim() ?? string.Empty,
                SentAtUtc = DateTime.UtcNow,
                IsRead = false
            };

            _context.Messages.Add(msg);
            await _context.SaveChangesAsync();

            var created = await _context.Messages
                .AsNoTracking()
                .Include(m => m.FromUser)
                .Include(m => m.ToUser)
                .FirstAsync(m => m.UserMessageID == msg.UserMessageID);

            return Ok(ToReadDto(created));
        }

        [HttpPost("{messageId}/read")]
        public async Task<IActionResult> MarkRead(int messageId)
        {
            var msg = await _context.Messages.FirstOrDefaultAsync(m => m.UserMessageID == messageId);
            if (msg == null) return NotFound();

            msg.IsRead = true;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{messageId}")]
        public async Task<IActionResult> DeleteMessage(int messageId)
        {
            var msg = await _context.Messages.FirstOrDefaultAsync(m => m.UserMessageID == messageId);
            if (msg == null) return NotFound();

            _context.Messages.Remove(msg);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private static MessageReadDto ToReadDto(UserMessage m) => new()
        {
            UserMessageID = m.UserMessageID,
            FromUser = TripMapper.ToUserSummary(m.FromUser ?? new User { UserID = m.FromUserID, UserName = "", DisplayName = "" }),
            ToUser = TripMapper.ToUserSummary(m.ToUser ?? new User { UserID = m.ToUserID, UserName = "", DisplayName = "" }),
            Subject = m.Subject,
            Body = m.Body,
            SentAtUtc = m.SentAtUtc,
            IsRead = m.IsRead
        };
    }
}
