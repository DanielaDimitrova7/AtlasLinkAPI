using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

using AtlasLinkAPI.Controllers;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.Models;
using AtlasLinkAPI.DTOs;

namespace AtlasLinkAPI.Tests.Controllers
{
    [TestFixture]
    public class PlaceControllerTests
    {
        private AppDbContext _context = null!;
        private PlaceController _controller = null!;

        [SetUp]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new AppDbContext(options);

            // Users
            _context.Users.Add(new User
            {
                UserID = 1,
                UserName = "owner",
                DisplayName = "Owner",
                Email = "o@x.com",
                Bio = "-",
                Role = UserRole.User,
                PasswordHash = new byte[] { 1, 2, 3 }
            });

            // Trips (one completed, one planned)
            _context.TripPosts.AddRange(
                new TripPost
                {
                    TripPostID = 10,
                    OwnerUserID = 1,
                    Title = "Completed trip",
                    StartDate = DateTime.UtcNow.Date.AddDays(-5),
                    EndDate = DateTime.UtcNow.Date.AddDays(-1),
                    CoverImageUrl = "c",
                    Description = "d",
                    ModerationStatus = ModerationStatus.Approved,
                    Status = TripStatus.Completed,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-6),
                    CompletedAtUtc = DateTime.UtcNow.AddDays(-1)
                },
                new TripPost
                {
                    TripPostID = 11,
                    OwnerUserID = 1,
                    Title = "Planned trip",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(2),
                    CoverImageUrl = "c",
                    Description = "d",
                    ModerationStatus = ModerationStatus.Approved,
                    Status = TripStatus.Planned,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-1)
                }
            );

            _context.SaveChanges();

            _controller = new PlaceController(_context);
        }

        // ---------------- GET PLACES FOR TRIP ----------------

        [Test]
        public async Task GetPlacesForTrip_ReturnsOk_Empty_WhenNoVisitedPlaces()
        {
            var result = await _controller.GetPlacesForTrip(10);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            var list = ((System.Collections.Generic.IEnumerable<VisitedPlaceDTO.VisitedPlaceReadDto>)ok.Value!).ToList();

            Assert.That(list.Count, Is.EqualTo(0));
        }

        [Test]
        public async Task GetPlacesForTrip_ReturnsOk_AndOnlyForThatTrip()
        {
            _context.VisitedPlaces.AddRange(
                new VisitedPlace
                {
                    VisitedPlaceID = 1,
                    TripPostID = 10,
                    PlaceId = 101,
                    Name = "Rome",
                    Lat = 41.9,
                    Lng = 12.5,
                    VisitedAtUtc = DateTime.UtcNow.AddHours(-2)
                },
                new VisitedPlace
                {
                    VisitedPlaceID = 2,
                    TripPostID = 10,
                    PlaceId = 202,
                    Name = "Milan",
                    Lat = 45.46,
                    Lng = 9.19,
                    VisitedAtUtc = DateTime.UtcNow.AddHours(-1)
                },
                new VisitedPlace
                {
                    VisitedPlaceID = 3,
                    TripPostID = 11, // different trip
                    PlaceId = 303,
                    Name = "Sofia",
                    Lat = 42.69,
                    Lng = 23.32,
                    VisitedAtUtc = DateTime.UtcNow
                }
            );
            _context.SaveChanges();

            var result = await _controller.GetPlacesForTrip(10);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            var list = ((System.Collections.Generic.IEnumerable<VisitedPlaceDTO.VisitedPlaceReadDto>)ok.Value!).ToList();

            Assert.That(list.Count, Is.EqualTo(2));
            Assert.That(list.All(x => x.TripPostID == 10), Is.True);
        }

        [Test]
        public async Task GetPlacesForTrip_ReturnsOrderedByVisitedAtDesc()
        {
            _context.VisitedPlaces.AddRange(
                new VisitedPlace
                {
                    VisitedPlaceID = 1,
                    TripPostID = 10,
                    PlaceId = 101,
                    Name = "Old",
                    Lat = 1,
                    Lng = 1,
                    VisitedAtUtc = DateTime.UtcNow.AddDays(-2)
                },
                new VisitedPlace
                {
                    VisitedPlaceID = 2,
                    TripPostID = 10,
                    PlaceId = 202,
                    Name = "New",
                    Lat = 2,
                    Lng = 2,
                    VisitedAtUtc = DateTime.UtcNow.AddDays(-1)
                }
            );
            _context.SaveChanges();

            var result = await _controller.GetPlacesForTrip(10);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            var list = ((System.Collections.Generic.IEnumerable<VisitedPlaceDTO.VisitedPlaceReadDto>)ok.Value!).ToList();

            Assert.That(list.Count, Is.EqualTo(2));
            Assert.That(list[0].Name, Is.EqualTo("New"));
            Assert.That(list[1].Name, Is.EqualTo("Old"));
        }

        // ---------------- GET PLACES FOR USER ----------------

        [Test]
        public async Task GetPlacesForUser_ReturnsOk_OnlyFromCompletedTripsOwnedByUser()
        {
            _context.VisitedPlaces.AddRange(
                new VisitedPlace
                {
                    VisitedPlaceID = 1,
                    TripPostID = 10, // completed trip
                    PlaceId = 101,
                    Name = "Rome",
                    Lat = 41.9,
                    Lng = 12.5,
                    VisitedAtUtc = DateTime.UtcNow.AddHours(-2)
                },
                new VisitedPlace
                {
                    VisitedPlaceID = 2,
                    TripPostID = 11, // planned trip -> should NOT be returned
                    PlaceId = 202,
                    Name = "ShouldNotAppear",
                    Lat = 45.46,
                    Lng = 9.19,
                    VisitedAtUtc = DateTime.UtcNow.AddHours(-1)
                }
            );
            _context.SaveChanges();

            var result = await _controller.GetPlacesForUser(1);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            var list = ((System.Collections.Generic.IEnumerable<VisitedPlaceDTO.VisitedPlaceReadDto>)ok.Value!).ToList();

            Assert.That(list.Count, Is.EqualTo(1));
            Assert.That(list[0].PlaceId, Is.EqualTo(101));
            Assert.That(list[0].Name, Is.EqualTo("Rome"));
        }

        [Test]
        public async Task GetPlacesForUser_ReturnsOk_Empty_WhenNoCompletedVisitedPlaces()
        {
            // no visited places added
            var result = await _controller.GetPlacesForUser(1);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            var list = ((System.Collections.Generic.IEnumerable<VisitedPlaceDTO.VisitedPlaceReadDto>)ok.Value!).ToList();

            Assert.That(list.Count, Is.EqualTo(0));
        }
    }
}
