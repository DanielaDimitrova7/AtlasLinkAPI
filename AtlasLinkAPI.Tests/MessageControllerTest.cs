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
    public class MessageControllerTests
    {
        private AppDbContext _context = null!;
        private MessageController _controller = null!;

        [SetUp]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new AppDbContext(options);

            _context.Users.AddRange(
                new User { UserID = 1, UserName = "from", DisplayName = "From", Email = "f@x.com", Bio = "-", Role = UserRole.User, PasswordHash = new byte[] { 1 } },
                new User { UserID = 2, UserName = "to", DisplayName = "To", Email = "t@x.com", Bio = "-", Role = UserRole.User, PasswordHash = new byte[] { 1 } }
            );
            _context.SaveChanges();

            _controller = new MessageController(_context);
        }

        [Test]
        public async Task GetInbox_ReturnsOk()
        {
            var result = await _controller.GetInbox(2);
            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
        }

        [Test]
        public async Task GetSent_ReturnsOk()
        {
            var result = await _controller.GetSent(1);
            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
        }

        [Test]
        public async Task SendMessage_ReturnsBadRequest_WhenInvalidUsers()
        {
            var dto = new MessageDTO.SendMessageDto { FromUserID = 999, ToUserID = 2, Subject = "s", Body = "b" };
            var result = await _controller.SendMessage(dto);
            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task SendMessage_SavesMessage_AndAppearsInInboxAndSent()
        {
            var dto = new MessageDTO.SendMessageDto { FromUserID = 1, ToUserID = 2, Subject = "hi", Body = "hello" };
            var send = await _controller.SendMessage(dto);

            Assert.That(send.Result, Is.TypeOf<OkObjectResult>());
            Assert.That(_context.Messages.Count(), Is.EqualTo(1));

            var inbox = await _controller.GetInbox(2);
            var inboxOk = inbox.Result as OkObjectResult;
            var inboxItems = (System.Collections.Generic.IEnumerable<MessageDTO.MessageReadDto>)inboxOk!.Value!;
            Assert.That(inboxItems.Count(), Is.EqualTo(1));

            var sent = await _controller.GetSent(1);
            var sentOk = sent.Result as OkObjectResult;
            var sentItems = (System.Collections.Generic.IEnumerable<MessageDTO.MessageReadDto>)sentOk!.Value!;
            Assert.That(sentItems.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task MarkRead_ReturnsNotFound_WhenMissing()
        {
            var result = await _controller.MarkRead(123);
            Assert.That(result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task MarkRead_SetsIsRead_WhenExists()
        {
            _context.Messages.Add(new UserMessage
            {
                UserMessageID = 1,
                FromUserID = 1,
                ToUserID = 2,
                Subject = "s",
                Body = "b",
                SentAtUtc = DateTime.UtcNow,
                IsRead = false
            });
            _context.SaveChanges();

            var result = await _controller.MarkRead(1);

            Assert.That(result, Is.TypeOf<NoContentResult>());
            Assert.That(_context.Messages.Single().IsRead, Is.True);
        }

        [Test]
        public async Task DeleteMessage_ReturnsNotFound_WhenMissing()
        {
            var result = await _controller.DeleteMessage(123);
            Assert.That(result, Is.TypeOf<NotFoundResult>());
        }

        [Test]
        public async Task DeleteMessage_Deletes_WhenExists()
        {
            _context.Messages.Add(new UserMessage
            {
                UserMessageID = 1,
                FromUserID = 1,
                ToUserID = 2,
                Subject = "s",
                Body = "b",
                SentAtUtc = DateTime.UtcNow,
                IsRead = false
            });
            _context.SaveChanges();

            var result = await _controller.DeleteMessage(1);

            Assert.That(result, Is.TypeOf<NoContentResult>());
            Assert.That(_context.Messages.Any(), Is.False);
        }
    }
}
