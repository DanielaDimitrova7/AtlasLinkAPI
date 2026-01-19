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
    public class TripControllerTests
    {
        private AppDbContext _context = null!;
        private TripController _controller = null!;

        [SetUp]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new AppDbContext(options);

            _context.Users.AddRange(
                new User
                {
                    UserID = 1,
                    UserName = "u1",
                    DisplayName = "User 1",
                    Email = "u1@x.com",
                    Bio = "-",
                    Role = UserRole.User,
                    PasswordHash = new byte[] { 1, 2, 3 }
                },
                new User
                {
                    UserID = 2,
                    UserName = "admin",
                    DisplayName = "Admin",
                    Email = "admin@x.com",
                    Bio = "-",
                    Role = UserRole.Admin,
                    PasswordHash = new byte[] { 1, 2, 3 }
                }
            );

            _context.SaveChanges();
            _controller = new TripController(_context);
        }

        // ---------------- GET FEED ----------------

        [Test]
        public async Task GetFeed_ReturnsOnlyApprovedTrips()
        {
            _context.TripPosts.AddRange(
                new TripPost
                {
                    TripPostID = 1,
                    OwnerUserID = 1,
                    Title = "Pending trip",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(2),
                    CoverImageUrl = "x",
                    Description = "x",
                    ModerationStatus = ModerationStatus.Pending
                },
                new TripPost
                {
                    TripPostID = 2,
                    OwnerUserID = 1,
                    Title = "Approved trip",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(2),
                    CoverImageUrl = "x",
                    Description = "x",
                    ModerationStatus = ModerationStatus.Approved
                }
            );
            _context.SaveChanges();

            var result = await _controller.GetFeed();

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());

            var ok = (OkObjectResult)result.Result!;
            var list = ((System.Collections.Generic.IEnumerable<TripDTO.TripFeedItemDto>)ok.Value!).ToList();

            Assert.That(list.Count, Is.EqualTo(1));
            Assert.That(list[0].TripPostID, Is.EqualTo(2));
            Assert.That(list[0].ModerationStatus, Is.EqualTo(ModerationStatus.Approved));
        }

        // ---------------- GET DETAILS ----------------

        [Test]
        public async Task GetTripDetails_ReturnsNotFound_WhenMissing()
        {
            var result = await _controller.GetTripDetails(999);
            Assert.That(result.Result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task GetTripDetails_ReturnsNotFound_WhenPending_AndNoViewer()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 10,
                OwnerUserID = 1,
                Title = "Pending",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(1),
                CoverImageUrl = "x",
                Description = "x",
                ModerationStatus = ModerationStatus.Pending
            });
            _context.SaveChanges();

            var result = await _controller.GetTripDetails(10);
            Assert.That(result.Result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task GetTripDetails_ReturnsOk_WhenPending_AndViewerIsOwner()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 11,
                OwnerUserID = 1,
                Title = "Pending",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(1),
                CoverImageUrl = "x",
                Description = "x",
                ModerationStatus = ModerationStatus.Pending
            });
            _context.SaveChanges();

            var result = await _controller.GetTripDetails(11, viewerUserId: 1);
            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
        }

        [Test]
        public async Task GetTripDetails_ReturnsOk_WhenPending_AndViewerIsAdmin()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 12,
                OwnerUserID = 1,
                Title = "Pending",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(1),
                CoverImageUrl = "x",
                Description = "x",
                ModerationStatus = ModerationStatus.Pending
            });
            _context.SaveChanges();

            var result = await _controller.GetTripDetails(12, viewerUserId: 2);
            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
        }

        // ---------------- CREATE ----------------

        [Test]
        public async Task CreateTrip_ReturnsBadRequest_WhenOwnerMissing()
        {
            var dto = new TripDTO.TripCreateDto
            {
                OwnerUserID = 999,
                Title = "Trip",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(2),
                CoverImageUrl = "cover",
                Description = "desc",
                ImageUrls = { "img1", "img2" }
            };

            var result = await _controller.CreateTrip(dto);

            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task CreateTrip_CreatesPendingTrip_WhenOwnerIsNormalUser()
        {
            var dto = new TripDTO.TripCreateDto
            {
                OwnerUserID = 1,
                Title = "Trip",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(2),
                CoverImageUrl = "cover",
                Description = "desc",
                ImageUrls = { "img1", "img2" }
            };

            var result = await _controller.CreateTrip(dto);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            Assert.That(_context.TripPosts.Count(), Is.EqualTo(1));
            Assert.That(_context.TripPosts.First().ModerationStatus, Is.EqualTo(ModerationStatus.Pending));
            Assert.That(_context.TripImages.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task CreateTrip_AutoApproves_WhenOwnerIsAdmin()
        {
            var dto = new TripDTO.TripCreateDto
            {
                OwnerUserID = 2,
                Title = "Admin Trip",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(2),
                CoverImageUrl = "cover",
                Description = "desc",
                ImageUrls = { "img1" }
            };

            var result = await _controller.CreateTrip(dto);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            Assert.That(_context.TripPosts.Count(), Is.EqualTo(1));
            Assert.That(_context.TripPosts.First().ModerationStatus, Is.EqualTo(ModerationStatus.Approved));
        }

        // ---------------- UPDATE ----------------

        [Test]
        public async Task UpdateTrip_ReturnsNotFound_WhenMissing()
        {
            var dto = new TripDTO.TripUpdateDto
            {
                Title = "New",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(1),
                CoverImageUrl = "c",
                Description = "d",
                Status = TripStatus.Planned
            };

            var result = await _controller.UpdateTrip(999, dto);

            Assert.That(result.Result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task UpdateTrip_UpdatesFields_AndSetsCompletedAt_WhenCompleted()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 20,
                OwnerUserID = 1,
                Title = "Trip",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(2),
                CoverImageUrl = "c",
                Description = "d",
                ModerationStatus = ModerationStatus.Approved,
                Status = TripStatus.Planned
            });
            _context.SaveChanges();

            var dto = new TripDTO.TripUpdateDto
            {
                Title = "Trip UPDATED",
                StartDate = DateTime.UtcNow.Date.AddDays(1),
                EndDate = DateTime.UtcNow.Date.AddDays(3),
                CoverImageUrl = "c2",
                Description = "d2",
                Status = TripStatus.Completed
            };

            var result = await _controller.UpdateTrip(20, dto);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());

            var trip = _context.TripPosts.First(t => t.TripPostID == 20);
            Assert.That(trip.Title, Is.EqualTo("Trip UPDATED"));
            Assert.That(trip.Status, Is.EqualTo(TripStatus.Completed));
            Assert.That(trip.CompletedAtUtc, Is.Not.Null);
        }

        // ---------------- ADD IMAGES ----------------

        [Test]
        public async Task AddImages_ReturnsNotFound_WhenTripMissing()
        {
            var dto = new TripDTO.AddImagesDto { ImageUrls = { "img1" } };
            var result = await _controller.AddImages(999, dto);

            Assert.That(result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task AddImages_AddsImages_WhenTripExists()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 30,
                OwnerUserID = 1,
                Title = "Trip",
                StartDate = DateTime.UtcNow.Date,
                CoverImageUrl = "c",
                Description = "d",
                ModerationStatus = ModerationStatus.Approved
            });
            _context.SaveChanges();

            var dto = new TripDTO.AddImagesDto { ImageUrls = { "img1", "img2" } };
            var result = await _controller.AddImages(30, dto);

            Assert.That(result, Is.TypeOf<NoContentResult>());
            Assert.That(_context.TripImages.Count(i => i.TripPostID == 30), Is.EqualTo(2));
        }

        // ---------------- COMPLETE ----------------

        [Test]
        public async Task CompleteTrip_ReturnsNotFound_WhenTripMissing()
        {
            var dto = new TripDTO.CompleteTripDto();
            var result = await _controller.CompleteTrip(999, dto);

            Assert.That(result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task CompleteTrip_SetsCompleted_AndStoresVisitedPlaces()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 50,
                OwnerUserID = 1,
                Title = "Trip",
                StartDate = DateTime.UtcNow.Date,
                CoverImageUrl = "c",
                Description = "d",
                ModerationStatus = ModerationStatus.Approved,
                Status = TripStatus.Planned
            });
            _context.SaveChanges();

            var dto = new TripDTO.CompleteTripDto();
            dto.VisitedPlaces.Add(new VisitedPlaceDTO.VisitedPlaceCreateDto
            {
                PlaceId = 101, // FIX: int вместо string
                Name = "Rome",
                Lat = 41.9,
                Lng = 12.5
            });

            var result = await _controller.CompleteTrip(50, dto);

            Assert.That(result, Is.TypeOf<NoContentResult>());

            var trip = _context.TripPosts.First(t => t.TripPostID == 50);
            Assert.That(trip.Status, Is.EqualTo(TripStatus.Completed));
            Assert.That(trip.CompletedAtUtc, Is.Not.Null);
            Assert.That(_context.VisitedPlaces.Count(v => v.TripPostID == 50), Is.EqualTo(1));

            var vp = _context.VisitedPlaces.First(v => v.TripPostID == 50);
            Assert.That(vp.PlaceId, Is.EqualTo(101));
        }
    }
}
