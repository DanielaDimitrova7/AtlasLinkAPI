using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

using AtlasLinkAPI.Controllers;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.Models;
using static AtlasLinkAPI.DTOs.CommentDTO;

namespace AtlasLinkAPI.Tests.Controllers
{
    [TestFixture]
    public class CommentControllerTests
    {
        private AppDbContext _context = null!;
        private CommentController _controller = null!;

        [SetUp]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new AppDbContext(options);

            // Users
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
                    UserName = "u2",
                    DisplayName = "User 2",
                    Email = "u2@x.com",
                    Bio = "-",
                    Role = UserRole.User,
                    PasswordHash = new byte[] { 1, 2, 3 }
                },
                new User
                {
                    UserID = 3,
                    UserName = "admin",
                    DisplayName = "Admin",
                    Email = "admin@x.com",
                    Bio = "-",
                    Role = UserRole.Admin,
                    PasswordHash = new byte[] { 1, 2, 3 }
                }
            );

            // Trips (one approved, one pending)
            _context.TripPosts.AddRange(
                new TripPost
                {
                    TripPostID = 10,
                    OwnerUserID = 1,
                    Title = "Approved trip",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(1),
                    CoverImageUrl = "c",
                    Description = "d",
                    ModerationStatus = ModerationStatus.Approved,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new TripPost
                {
                    TripPostID = 11,
                    OwnerUserID = 1,
                    Title = "Pending trip",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(1),
                    CoverImageUrl = "c",
                    Description = "d",
                    ModerationStatus = ModerationStatus.Pending,
                    CreatedAtUtc = DateTime.UtcNow
                }
            );

            _context.SaveChanges();
            _controller = new CommentController(_context);
        }

        // ---------------- GET COMMENTS FOR TRIP ----------------

        [Test]
        public async Task GetCommentsForTrip_ReturnsOk_Empty_WhenNoComments()
        {
            var result = await _controller.GetCommentsForTrip(tripId: 10);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            var list = ((System.Collections.Generic.IEnumerable<CommentReadDto>)ok.Value!).ToList();

            Assert.That(list.Count, Is.EqualTo(0));
        }

        [Test]
        public async Task GetCommentsForTrip_ReturnsOk_Empty_EvenIfTripDoesNotExist()
        {
            // Controller НЕ проверява дали trip съществува -> Ok([])
            var result = await _controller.GetCommentsForTrip(tripId: 999);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            var list = ((System.Collections.Generic.IEnumerable<CommentReadDto>)ok.Value!).ToList();

            Assert.That(list.Count, Is.EqualTo(0));
        }

        [Test]
        public async Task GetCommentsForTrip_ReturnsOk_AndOrdersByCreatedAtDesc()
        {
            _context.Comments.AddRange(
                new Comment
                {
                    CommentID = 1,
                    TripPostID = 10,
                    UserID = 1,
                    Content = "older",
                    CreatedAtUtc = DateTime.UtcNow.AddMinutes(-10)
                },
                new Comment
                {
                    CommentID = 2,
                    TripPostID = 10,
                    UserID = 2,
                    Content = "newer",
                    CreatedAtUtc = DateTime.UtcNow.AddMinutes(-1)
                }
            );
            _context.SaveChanges();

            var result = await _controller.GetCommentsForTrip(tripId: 10);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            var list = ((System.Collections.Generic.IEnumerable<CommentReadDto>)ok.Value!).ToList();

            Assert.That(list.Count, Is.EqualTo(2));
            Assert.That(list[0].Content, Is.EqualTo("newer"));
            Assert.That(list[1].Content, Is.EqualTo("older"));
        }

        // ---------------- CREATE COMMENT ----------------

        [Test]
        public async Task CreateComment_ReturnsBadRequest_WhenUserMissing()
        {
            var dto = new CommentCreateDto
            {
                TripPostID = 10,
                UserID = 999,
                Content = "hi"
            };

            var result = await _controller.CreateComment(dto);

            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
            Assert.That(_context.Comments.Any(), Is.False);
        }

        [Test]
        public async Task CreateComment_ReturnsBadRequest_WhenTripMissing()
        {
            var dto = new CommentCreateDto
            {
                TripPostID = 999,
                UserID = 1,
                Content = "hi"
            };

            var result = await _controller.CreateComment(dto);

            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
            Assert.That(_context.Comments.Any(), Is.False);
        }

        [Test]
        public async Task CreateComment_ReturnsBadRequest_WhenTripNotApproved()
        {
            var dto = new CommentCreateDto
            {
                TripPostID = 11, // pending
                UserID = 1,
                Content = "hi"
            };

            var result = await _controller.CreateComment(dto);

            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
            Assert.That(_context.Comments.Any(), Is.False);
        }

        [Test]
        public async Task CreateComment_ReturnsBadRequest_WhenContentEmpty()
        {
            var dto = new CommentCreateDto
            {
                TripPostID = 10,
                UserID = 1,
                Content = "   "
            };

            var result = await _controller.CreateComment(dto);

            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
            Assert.That(_context.Comments.Any(), Is.False);
        }

        [Test]
        public async Task CreateComment_ReturnsOk_AndStoresTrimmedContent_WhenTripApproved()
        {
            var dto = new CommentCreateDto
            {
                TripPostID = 10,
                UserID = 1,
                Content = "   hello   "
            };

            var result = await _controller.CreateComment(dto);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            Assert.That(_context.Comments.Count(), Is.EqualTo(1));

            var c = _context.Comments.First();
            Assert.That(c.TripPostID, Is.EqualTo(10));
            Assert.That(c.UserID, Is.EqualTo(1));
            Assert.That(c.Content, Is.EqualTo("hello"));
        }

        // ---------------- DELETE COMMENT ----------------

        [Test]
        public async Task DeleteComment_ReturnsNotFound_WhenMissing()
        {
            var result = await _controller.DeleteComment(id: 999, requesterUserId: 1);

            Assert.That(result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task DeleteComment_ReturnsBadRequest_WhenRequesterMissing()
        {
            _context.Comments.Add(new Comment
            {
                CommentID = 10,
                TripPostID = 10,
                UserID = 1,
                Content = "x",
                CreatedAtUtc = DateTime.UtcNow
            });
            _context.SaveChanges();

            var result = await _controller.DeleteComment(id: 10, requesterUserId: 999);

            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
            Assert.That(_context.Comments.Any(c => c.CommentID == 10), Is.True);
        }

        [Test]
        public async Task DeleteComment_ReturnsForbid_WhenRequesterNotOwnerOrAdmin()
        {
            _context.Comments.Add(new Comment
            {
                CommentID = 11,
                TripPostID = 10,
                UserID = 1,
                Content = "x",
                CreatedAtUtc = DateTime.UtcNow
            });
            _context.SaveChanges();

            var result = await _controller.DeleteComment(id: 11, requesterUserId: 2);

            Assert.That(result, Is.TypeOf<ForbidResult>());
            Assert.That(_context.Comments.Any(c => c.CommentID == 11), Is.True);
        }


        [Test]
        public async Task DeleteComment_Deletes_WhenOwner()
        {
            _context.Comments.Add(new Comment
            {
                CommentID = 12,
                TripPostID = 10,
                UserID = 1,
                Content = "x",
                CreatedAtUtc = DateTime.UtcNow
            });
            _context.SaveChanges();

            var result = await _controller.DeleteComment(id: 12, requesterUserId: 1);

            Assert.That(result, Is.TypeOf<NoContentResult>());
            Assert.That(_context.Comments.Any(c => c.CommentID == 12), Is.False);
        }

        [Test]
        public async Task DeleteComment_Deletes_WhenAdmin()
        {
            _context.Comments.Add(new Comment
            {
                CommentID = 13,
                TripPostID = 10,
                UserID = 1,
                Content = "x",
                CreatedAtUtc = DateTime.UtcNow
            });
            _context.SaveChanges();

            var result = await _controller.DeleteComment(id: 13, requesterUserId: 3); // admin

            Assert.That(result, Is.TypeOf<NoContentResult>());
            Assert.That(_context.Comments.Any(c => c.CommentID == 13), Is.False);
        }
    }
}
