using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.DTOs;
using AtlasLinkAPI.Models;
using AtlasLinkAPI.Service;
using AtlasLinkAPI.Mapping;
using static AtlasLinkAPI.DTOs.UserDTO;

namespace AtlasLinkAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly PasswordService _passwordService = new();

        public UserController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<UserReadDto>> GetUserById(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == id);
            if (user == null) return NotFound();

            return Ok(ToReadDto(user));
        }

        [HttpPost("register")]
        public async Task<ActionResult<UserReadDto>> RegisterAsync(UserCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.UserName) || string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Username and password are required.");

            if (await _context.Users.AnyAsync(u => u.UserName == dto.UserName))
                return BadRequest("Username already exists.");

            if (!string.IsNullOrWhiteSpace(dto.Email) && await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("Email already exists.");

            var user = new User
            {
                UserName = dto.UserName.Trim(),
                DisplayName = string.IsNullOrWhiteSpace(dto.DisplayName) ? dto.UserName.Trim() : dto.DisplayName.Trim(),
                Email = dto.Email.Trim(),
                Bio = dto.Bio?.Trim() ?? string.Empty,
            };

            var hashed = _passwordService.HashPassword(dto.Password);
            user.PasswordHash = Convert.FromBase64String(hashed);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(ToReadDto(user));
        }

        [HttpPost("login")]
        public async Task<ActionResult<object>> Login(UserLoginDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == dto.UserName);
            if (user == null) return Unauthorized("Invalid username or password.");

            var storedHash = Convert.ToBase64String(user.PasswordHash);
            if (!_passwordService.VerifyPassword(dto.Password, storedHash))
                return Unauthorized("Invalid username or password.");

            // Template backend: returning user payload (JWT can be added later)
            return Ok(new
            {
                Message = $"Welcome, {user.DisplayName}!",
                User = ToReadDto(user)
            });
        }

        [HttpGet("{id}/profile")]
        public async Task<ActionResult<UserProfileDto>> GetProfile(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == id);
            if (user == null) return NotFound();

            var myTrips = await _context.TripPosts
                .AsNoTracking()
                .Where(t => t.OwnerUserID == id)
                .Include(t => t.Owner)
                .Include(t => t.InterestedUsers)
                .Include(t => t.Comments)
                .OrderByDescending(t => t.CreatedAtUtc)
                .ToListAsync();

            var interestedTripIds = await _context.TripInterests
                .AsNoTracking()
                .Where(i => i.UserID == id)
                .Select(i => i.TripPostID)
                .ToListAsync();

            var interestedTrips = await _context.TripPosts
                .AsNoTracking()
                .Where(t => interestedTripIds.Contains(t.TripPostID) && t.ModerationStatus == ModerationStatus.Approved)
                .Include(t => t.Owner)
                .Include(t => t.InterestedUsers)
                .Include(t => t.Comments)
                .OrderByDescending(t => t.CreatedAtUtc)
                .ToListAsync();

            var visited = await _context.VisitedPlaces
                .AsNoTracking()
                .Where(v => v.TripPost!.OwnerUserID == id)
                .Include(v => v.TripPost)
                .ToListAsync();

            return Ok(new UserProfileDto
            {
                User = ToReadDto(user),
                MyTrips = myTrips.Select(TripMapper.ToFeedItemDto).ToList(),
                InterestedTrips = interestedTrips.Select(TripMapper.ToFeedItemDto).ToList(),
                MyVisitedPlaces = visited.Select(TripMapper.ToVisitedPlaceReadDto).ToList()
            });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == id);
            if (user == null) return NotFound();

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private static UserReadDto ToReadDto(User user) => new()
        {
            UserID = user.UserID,
            UserName = user.UserName,
            DisplayName = user.DisplayName,
            Email = user.Email,
            Bio = user.Bio,
            Role = user.Role
        };
    }
}
