using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

using AtlasLinkAPI.Controllers;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.Models;
using AtlasLinkAPI.Service;
using static AtlasLinkAPI.DTOs.UserDTO;

namespace AtlasLinkAPI.Tests.Controllers
{
    [TestFixture]
    public class UserControllerTests
    {
        private AppDbContext _context = null!;
        private UserController _controller = null!;
        private PasswordService _ps = null!;

        [SetUp]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new AppDbContext(options);
            _ps = new PasswordService();

            _controller = new UserController(_context);
        }

        // ---------------- GET USER BY ID ----------------

        [Test]
        public async Task GetUserById_ReturnsNotFound_WhenMissing()
        {
            var result = await _controller.GetUserById(999);
            Assert.That(result.Result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task GetUserById_ReturnsOk_WhenExists()
        {
            _context.Users.Add(new User
            {
                UserID = 1,
                UserName = "u1",
                DisplayName = "User 1",
                Email = "u1@x.com",
                Bio = "-",
                Role = UserRole.User,
                PasswordHash = Convert.FromBase64String(_ps.HashPassword("123456"))
            });
            _context.SaveChanges();

            var result = await _controller.GetUserById(1);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            Assert.That(ok.Value, Is.TypeOf<UserReadDto>());
        }

        // ---------------- REGISTER ----------------

        [Test]
        public async Task RegisterAsync_ReturnsBadRequest_WhenUsernameOrPasswordMissing()
        {
            var dto = new UserCreateDto
            {
                UserName = "",
                Password = ""
            };

            var result = await _controller.RegisterAsync(dto);

            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task RegisterAsync_ReturnsBadRequest_WhenUsernameAlreadyExists()
        {
            _context.Users.Add(new User
            {
                UserID = 1,
                UserName = "ivan",
                DisplayName = "Ivan",
                Email = "old@x.com",
                Bio = "-",
                Role = UserRole.User,
                PasswordHash = Convert.FromBase64String(_ps.HashPassword("123456"))
            });
            _context.SaveChanges();

            var dto = new UserCreateDto
            {
                UserName = "ivan",
                DisplayName = "Ivan 2",
                Email = "new@x.com",
                Bio = "bio",
                Password = "123456"
            };

            var result = await _controller.RegisterAsync(dto);

            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
            Assert.That(_context.Users.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task RegisterAsync_ReturnsBadRequest_WhenEmailAlreadyExists()
        {
            _context.Users.Add(new User
            {
                UserID = 1,
                UserName = "u1",
                DisplayName = "U1",
                Email = "ivan@x.com",
                Bio = "-",
                Role = UserRole.User,
                PasswordHash = Convert.FromBase64String(_ps.HashPassword("123456"))
            });
            _context.SaveChanges();

            var dto = new UserCreateDto
            {
                UserName = "ivan2",
                DisplayName = "Ivan 2",
                Email = "ivan@x.com",
                Bio = "bio",
                Password = "123456"
            };

            var result = await _controller.RegisterAsync(dto);

            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
            Assert.That(_context.Users.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task RegisterAsync_ReturnsOk_AndCreatesUser_WhenValid()
        {
            var dto = new UserCreateDto
            {
                UserName = "ivan",
                DisplayName = "Ivan",
                Email = "ivan@x.com",
                Bio = "bio",
                Password = "123456"
            };

            var result = await _controller.RegisterAsync(dto);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            Assert.That(_context.Users.Count(), Is.EqualTo(1));

            var u = _context.Users.First();
            Assert.That(u.UserName, Is.EqualTo("ivan"));
            Assert.That(u.DisplayName, Is.EqualTo("Ivan"));
            Assert.That(u.Email, Is.EqualTo("ivan@x.com"));
            Assert.That(u.PasswordHash, Is.Not.Null);
            Assert.That(u.PasswordHash.Length, Is.GreaterThan(0));
        }

        // ---------------- LOGIN ----------------

        [Test]
        public async Task Login_ReturnsUnauthorized_WhenUserMissing()
        {
            var dto = new UserLoginDto
            {
                UserName = "missing",
                Password = "123456"
            };

            var result = await _controller.Login(dto);

            Assert.That(result.Result, Is.TypeOf<UnauthorizedObjectResult>());
        }

        [Test]
        public async Task Login_ReturnsUnauthorized_WhenPasswordWrong()
        {
            _context.Users.Add(new User
            {
                UserID = 1,
                UserName = "ivan",
                DisplayName = "Ivan",
                Email = "ivan@x.com",
                Bio = "-",
                Role = UserRole.User,
                PasswordHash = Convert.FromBase64String(_ps.HashPassword("correct"))
            });
            _context.SaveChanges();

            var dto = new UserLoginDto
            {
                UserName = "ivan",
                Password = "wrong"
            };

            var result = await _controller.Login(dto);

            Assert.That(result.Result, Is.TypeOf<UnauthorizedObjectResult>());
        }

        [Test]
        public async Task Login_ReturnsOk_WhenPasswordCorrect()
        {
            _context.Users.Add(new User
            {
                UserID = 1,
                UserName = "ivan",
                DisplayName = "Ivan",
                Email = "ivan@x.com",
                Bio = "-",
                Role = UserRole.User,
                PasswordHash = Convert.FromBase64String(_ps.HashPassword("123456"))
            });
            _context.SaveChanges();

            var dto = new UserLoginDto
            {
                UserName = "ivan",
                Password = "123456"
            };

            var result = await _controller.Login(dto);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
        }

        // ---------------- PROFILE ----------------

        [Test]
        public async Task GetProfile_ReturnsNotFound_WhenUserMissing()
        {
            var result = await _controller.GetProfile(999);
            Assert.That(result.Result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task GetProfile_ReturnsOk_WhenUserExists()
        {
            var user = new User
            {
                UserID = 1,
                UserName = "ivan",
                DisplayName = "Ivan",
                Email = "ivan@x.com",
                Bio = "-",
                Role = UserRole.User,
                PasswordHash = Convert.FromBase64String(_ps.HashPassword("123456"))
            };

            var other = new User
            {
                UserID = 2,
                UserName = "u2",
                DisplayName = "U2",
                Email = "u2@x.com",
                Bio = "-",
                Role = UserRole.User,
                PasswordHash = Convert.FromBase64String(_ps.HashPassword("123456"))
            };

            _context.Users.AddRange(user, other);

            var myTrip = new TripPost
            {
                TripPostID = 10,
                OwnerUserID = 1,
                Title = "My trip",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(2),
                CoverImageUrl = "c",
                Description = "d",
                ModerationStatus = ModerationStatus.Approved
            };

            var otherTrip = new TripPost
            {
                TripPostID = 11,
                OwnerUserID = 2,
                Title = "Other trip",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(3),
                CoverImageUrl = "c",
                Description = "d",
                ModerationStatus = ModerationStatus.Approved
            };

            _context.TripPosts.AddRange(myTrip, otherTrip);

            _context.TripInterests.Add(new TripInterest
            {
                TripPostID = 11,
                UserID = 1,
                CreatedAtUtc = DateTime.UtcNow
            });

            // visited place за моя trip (FIX: PlaceId е int)
            _context.VisitedPlaces.Add(new VisitedPlace
            {
                VisitedPlaceID = 1,
                TripPostID = 10,
                TripPost = myTrip,
                PlaceId = 101, // FIX: беше "rome"
                Name = "Rome",
                Lat = 41.9,
                Lng = 12.5,
                VisitedAtUtc = DateTime.UtcNow
            });

            _context.SaveChanges();

            var result = await _controller.GetProfile(1);

            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var ok = (OkObjectResult)result.Result!;
            Assert.That(ok.Value, Is.TypeOf<UserProfileDto>());

            var profile = (UserProfileDto)ok.Value!;
            Assert.That(profile.User.UserID, Is.EqualTo(1));
            Assert.That(profile.MyTrips.Count, Is.EqualTo(1));
            Assert.That(profile.InterestedTrips.Count, Is.EqualTo(1));
            Assert.That(profile.MyVisitedPlaces.Count, Is.EqualTo(1));
        }

        // ---------------- DELETE USER ----------------

        [Test]
        public async Task DeleteUser_ReturnsNotFound_WhenMissing()
        {
            var result = await _controller.DeleteUser(999);
            Assert.That(result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task DeleteUser_ReturnsNoContent_AndDeletes_WhenExists()
        {
            _context.Users.Add(new User
            {
                UserID = 1,
                UserName = "ivan",
                DisplayName = "Ivan",
                Email = "ivan@x.com",
                Bio = "-",
                Role = UserRole.User,
                PasswordHash = Convert.FromBase64String(_ps.HashPassword("123456"))
            });
            _context.SaveChanges();

            var result = await _controller.DeleteUser(1);

            Assert.That(result, Is.TypeOf<NoContentResult>());
            Assert.That(_context.Users.Any(u => u.UserID == 1), Is.False);
        }
    }
}
