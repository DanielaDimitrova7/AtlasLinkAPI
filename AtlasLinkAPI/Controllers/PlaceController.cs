using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.DTOs;
using AtlasLinkAPI.Mapping;

namespace AtlasLinkAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PlaceController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PlaceController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("trip/{tripId}")]
        public async Task<ActionResult<IEnumerable<VisitedPlaceDTO.VisitedPlaceReadDto>>> GetPlacesForTrip(int tripId)
        {
            var places = await _context.VisitedPlaces
                .AsNoTracking()
                .Where(v => v.TripPostID == tripId)
                .OrderByDescending(v => v.VisitedAtUtc)
                .ToListAsync();

            return Ok(places.Select(TripMapper.ToVisitedPlaceReadDto));
        }

        /// <summary>
        /// All visited places from completed trips owned by the user.
        /// </summary>
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<VisitedPlaceDTO.VisitedPlaceReadDto>>> GetPlacesForUser(int userId)
        {
            var places = await _context.VisitedPlaces
                .AsNoTracking()
                .Where(v => v.TripPost != null &&
                            v.TripPost.OwnerUserID == userId &&
                            v.TripPost.Status == Models.TripStatus.Completed)
                .Include(v => v.TripPost)
                .OrderByDescending(v => v.VisitedAtUtc)
                .ToListAsync();

            return Ok(places.Select(TripMapper.ToVisitedPlaceReadDto));
        }
    }
}
