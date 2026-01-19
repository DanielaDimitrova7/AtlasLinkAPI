using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

using AtlasLinkAPI.Controllers;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.Models;
using static AtlasLinkAPI.DTOs.TripDTO;

namespace AtlasLinkAPI.Tests.Controllers
{
    [TestFixture]
    public class AdminControllerTests
    {
        private AppDbContext _context = null!;
        private AdminController _controller = null!;

        [SetUp]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new AppDbContext(options);

            // Seed users
            _context.Users.AddRange(
                new User
                {
                    UserID = 1,
                    UserName = "user",
                    DisplayName = "User",
                    Email = "user@x.com",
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

            _controller = new AdminController(_context);
        }

        // ---------------- GET PENDING TRIPS ----------------

        [Test]
        public async Task GetPendingTrips_ReturnsBadRequest_WhenAdminUserNotFound()
        {
            var result = await _controller.GetPendingTrips(adminUserId: 999, page: 1, pageSize: 20);

            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task GetPendingTrips_ReturnsForbid_WhenUserNotAdmin()
        {
            var result = await _controller.GetPendingTrips(adminUserId: 1, page: 1, pageSize: 20);

            Assert.That(result, Is.TypeOf<ForbidResult>());
        }

        [Test]
        public async Task GetPendingTrips_ReturnsOk_AndOnlyPendingTrips()
        {
            _context.TripPosts.AddRange(
                new TripPost
                {
                    TripPostID = 1,
                    OwnerUserID = 1,
                    Title = "Pending 1",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(1),
                    CoverImageUrl = "c",
                    Description = "d",
                    ModerationStatus = ModerationStatus.Pending,
                    CreatedAtUtc = DateTime.UtcNow.AddMinutes(-10)
                },
                new TripPost
                {
                    TripPostID = 2,
                    OwnerUserID = 1,
                    Title = "Approved",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(1),
                    CoverImageUrl = "c",
                    Description = "d",
                    ModerationStatus = ModerationStatus.Approved,
                    CreatedAtUtc = DateTime.UtcNow.AddMinutes(-5)
                },
                new TripPost
                {
                    TripPostID = 3,
                    OwnerUserID = 1,
                    Title = "Pending 2",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(1),
                    CoverImageUrl = "c",
                    Description = "d",
                    ModerationStatus = ModerationStatus.Pending,
                    CreatedAtUtc = DateTime.UtcNow.AddMinutes(-1)
                }
            );
            _context.SaveChanges();

            var result = await _controller.GetPendingTrips(adminUserId: 2, page: 1, pageSize: 20);

            Assert.That(result, Is.TypeOf<OkObjectResult>());

            var ok = (OkObjectResult)result;
            Assert.That(ok.Value, Is.Not.Null);

            // Controller връща DTO списък (TripFeedItemDto)
            var list = ((System.Collections.IEnumerable)ok.Value!).Cast<object>().ToList();
            Assert.That(list.Count, Is.EqualTo(2));
        }

        // ---------------- MODERATE TRIP ----------------

        [Test]
        public async Task ModerateTrip_ReturnsBadRequest_WhenAdminUserNotFound()
        {
            var dto = new ModerateTripDto
            {
                AdminUserID = 999,
                ModerationStatus = ModerationStatus.Approved,
                Note = "ok"
            };

            var result = await _controller.ModerateTrip(tripId: 1, dto);

            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task ModerateTrip_ReturnsForbid_WhenUserNotAdmin()
        {
            var dto = new ModerateTripDto
            {
                AdminUserID = 1,
                ModerationStatus = ModerationStatus.Approved,
                Note = "ok"
            };

            var result = await _controller.ModerateTrip(tripId: 1, dto);

            Assert.That(result, Is.TypeOf<ForbidResult>());
        }

        [Test]
        public async Task ModerateTrip_ReturnsBadRequest_WhenStatusIsInvalid()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 10,
                OwnerUserID = 1,
                Title = "Pending",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(1),
                CoverImageUrl = "c",
                Description = "d",
                ModerationStatus = ModerationStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            });
            _context.SaveChanges();

            var dto = new ModerateTripDto
            {
                AdminUserID = 2,
                ModerationStatus = ModerationStatus.Pending, // НЕ е позволено (трябва Approved или Rejected)
                Note = "no"
            };

            var result = await _controller.ModerateTrip(tripId: 10, dto);

            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task ModerateTrip_ReturnsNotFound_WhenTripMissing()
        {
            var dto = new ModerateTripDto
            {
                AdminUserID = 2,
                ModerationStatus = ModerationStatus.Approved,
                Note = "ok"
            };

            var result = await _controller.ModerateTrip(tripId: 999, dto);

            Assert.That(result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task ModerateTrip_SetsApproved_AndReturnsOk_WhenAdminApproves()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 11,
                OwnerUserID = 1,
                Title = "Pending",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(1),
                CoverImageUrl = "c",
                Description = "d",
                ModerationStatus = ModerationStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            });
            _context.SaveChanges();

            var dto = new ModerateTripDto
            {
                AdminUserID = 2,
                ModerationStatus = ModerationStatus.Approved,
                Note = "ok"
            };

            var result = await _controller.ModerateTrip(tripId: 11, dto);

            Assert.That(result, Is.TypeOf<OkObjectResult>());

            var trip = _context.TripPosts.First(t => t.TripPostID == 11);
            Assert.That(trip.ModerationStatus, Is.EqualTo(ModerationStatus.Approved));
            Assert.That(trip.ModeratedByUserID, Is.EqualTo(2));
            Assert.That(trip.ModeratedAtUtc, Is.Not.Null);
            Assert.That(trip.ModerationNote, Is.EqualTo("ok"));
        }

        [Test]
        public async Task ModerateTrip_SetsRejected_AndTrimsNote()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 12,
                OwnerUserID = 1,
                Title = "Pending",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(1),
                CoverImageUrl = "c",
                Description = "d",
                ModerationStatus = ModerationStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            });
            _context.SaveChanges();

            var dto = new ModerateTripDto
            {
                AdminUserID = 2,
                ModerationStatus = ModerationStatus.Rejected,
                Note = "   nope   "
            };

            var result = await _controller.ModerateTrip(tripId: 12, dto);

            Assert.That(result, Is.TypeOf<OkObjectResult>());

            var trip = _context.TripPosts.First(t => t.TripPostID == 12);
            Assert.That(trip.ModerationStatus, Is.EqualTo(ModerationStatus.Rejected));
            Assert.That(trip.ModerationNote, Is.EqualTo("nope"));
        }

        // ---------------- DELETE COMMENT AS ADMIN ----------------

        [Test]
        public async Task DeleteCommentAsAdmin_ReturnsBadRequest_WhenAdminUserNotFound()
        {
            var result = await _controller.DeleteCommentAsAdmin(commentId: 1, adminUserId: 999);

            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task DeleteCommentAsAdmin_ReturnsForbid_WhenUserNotAdmin()
        {
            var result = await _controller.DeleteCommentAsAdmin(commentId: 1, adminUserId: 1);

            Assert.That(result, Is.TypeOf<ForbidResult>());
        }

        [Test]
        public async Task DeleteCommentAsAdmin_ReturnsNotFound_WhenCommentMissing()
        {
            var result = await _controller.DeleteCommentAsAdmin(commentId: 999, adminUserId: 2);

            Assert.That(result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task DeleteCommentAsAdmin_DeletesComment_WhenAdmin()
        {
            _context.TripPosts.Add(new TripPost
            {
                TripPostID = 20,
                OwnerUserID = 1,
                Title = "Trip",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(1),
                CoverImageUrl = "c",
                Description = "d",
                ModerationStatus = ModerationStatus.Approved,
                CreatedAtUtc = DateTime.UtcNow
            });

            _context.Comments.Add(new Comment
            {
                CommentID = 100,
                TripPostID = 20,
                UserID = 1,
                Content = "bad comment",
                CreatedAtUtc = DateTime.UtcNow
            });

            _context.SaveChanges();

            var result = await _controller.DeleteCommentAsAdmin(commentId: 100, adminUserId: 2);

            Assert.That(result, Is.TypeOf<NoContentResult>());
            Assert.That(_context.Comments.Any(c => c.CommentID == 100), Is.False);
        }
    }
}
