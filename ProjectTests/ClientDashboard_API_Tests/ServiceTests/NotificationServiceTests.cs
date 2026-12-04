using AutoMapper;
using ClientDashboard_API.Data;
using ClientDashboard_API.Dto_s;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Enums;
using ClientDashboard_API.Helpers;
using ClientDashboard_API.Interfaces.Services;
using ClientDashboard_API.Interfaces.Helpers;
using ClientDashboard_API.Services;
using Microsoft.EntityFrameworkCore;

namespace ClientDashboard_API_Tests.ServiceTests
{
    public class NotificationServiceTests
    {
        private readonly DataContext _context;
        private readonly UnitOfWork _unitOfWork;
        private readonly NotificationService _notificationService;

        public NotificationServiceTests()
        {
            var testUnitOfWork = new TestUnitOfWork();
            _context = testUnitOfWork.context;
            _unitOfWork = testUnitOfWork.unitOfWork;

            _notificationService = new NotificationService(_unitOfWork);
        }

        #region SendTrainerBlockReminderAsync Tests

        [Fact]
        public async Task TestSendTrainerBlockReminderSendsInAppNotificationSuccessfullyAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                NotificationsEnabled = false
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client
            {
                FirstName = "alice",
                TrainerId = trainer.Id,
                CurrentBlockSession = 8,
                TotalBlockSessions = 8
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var result = await _notificationService.SendTrainerBlockReminderAsync(trainer.Id, client.Id);

            Assert.NotNull(result);
            Assert.True(result.Success);
            Assert.Equal("john", result.Data);

            var notifications = await _context.Notification.ToListAsync();
            Assert.Single(notifications);
            Assert.Equal(CommunicationType.InApp, notifications[0].SentThrough);
            Assert.Equal(NotificationType.TrainerBlockCompletionReminder, notifications[0].ReminderType);
        }

        [Fact]
        public async Task TestSendTrainerBlockReminderReturnsNotFoundForNonExistentTrainerAsync()
        {
            var client = new Client
            {
                FirstName = "alice",
                CurrentBlockSession = 8,
                TotalBlockSessions = 8
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var result = await _notificationService.SendTrainerBlockReminderAsync(999, client.Id);

            Assert.NotNull(result);
            Assert.False(result.Success);
        }

        [Fact]
        public async Task TestSendTrainerBlockReminderReturnsNotFoundForNonExistentClientAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var result = await _notificationService.SendTrainerBlockReminderAsync(trainer.Id, 999);

            Assert.NotNull(result);
            Assert.False(result.Success);
        }

        #endregion

        #region SendTrainerPendingPaymentAlertAsync Tests

        [Fact]
        public async Task TestSendTrainerPendingPaymentAlertSendsInAppNotificationSuccessfullyAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                NotificationsEnabled = false
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client
            {
                FirstName = "alice",
                TrainerId = trainer.Id,
                CurrentBlockSession = 8,
                TotalBlockSessions = 8
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var result = await _notificationService.SendTrainerPendingPaymentAlertAsync(trainer.Id, client.Id);

            Assert.NotNull(result);
            Assert.True(result.Success);

            var notifications = await _context.Notification.ToListAsync();
            Assert.Single(notifications);
            Assert.Equal(CommunicationType.InApp, notifications[0].SentThrough);
            Assert.Equal(NotificationType.PendingPaymentCreatedAlert, notifications[0].ReminderType);
        }

        [Fact]
        public async Task TestSendTrainerPendingPaymentAlertReturnsNotFoundForNonExistentTrainerAsync()
        {
            var client = new Client
            {
                FirstName = "alice",
                CurrentBlockSession = 8,
                TotalBlockSessions = 8
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var result = await _notificationService.SendTrainerPendingPaymentAlertAsync(999, client.Id);

            Assert.NotNull(result);
            Assert.False(result.Success);
        }

        [Fact]
        public async Task TestSendTrainerPendingPaymentAlertReturnsNotFoundForNonExistentClientAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var result = await _notificationService.SendTrainerPendingPaymentAlertAsync(trainer.Id, 999);

            Assert.NotNull(result);
            Assert.False(result.Success);
        }

        #endregion

        #region SendTrainerDailySessionSyncNoticeAsync Tests

        [Fact]
        public async Task TestSendTrainerDailySessionSyncNoticeSendsInAppNotificationSuccessfullyAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                NotificationsEnabled = false
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var date = DateTime.UtcNow;
            var result = await _notificationService.SendTrainerDailySessionSyncNoticeAsync(trainer, 5, date);

            Assert.NotNull(result);
            Assert.True(result.Success);

            var notifications = await _context.Notification.ToListAsync();
            Assert.Single(notifications);
            Assert.Equal(CommunicationType.InApp, notifications[0].SentThrough);
            Assert.Equal(NotificationType.DailySessionSyncNotification, notifications[0].ReminderType);
            Assert.Null(notifications[0].ClientId);
        }

        [Fact]
        public async Task TestSendTrainerDailySessionSyncNoticeHandlesZeroSessionsAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                NotificationsEnabled = false
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var date = DateTime.UtcNow;
            var result = await _notificationService.SendTrainerDailySessionSyncNoticeAsync(trainer, 0, date);

            Assert.NotNull(result);
            Assert.True(result.Success);

            var notifications = await _context.Notification.ToListAsync();
            Assert.Single(notifications);
        }

        #endregion

        #region Notification Message Content Tests

        [Fact]
        public async Task TestTrainerBlockReminderMessageContainsClientNameAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                NotificationsEnabled = false
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client
            {
                FirstName = "alice",
                TrainerId = trainer.Id,
                CurrentBlockSession = 8,
                TotalBlockSessions = 8
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            await _notificationService.SendTrainerBlockReminderAsync(trainer.Id, client.Id);

            var notification = await _context.Notification.FirstOrDefaultAsync();
            Assert.NotNull(notification);
            Assert.Contains("alice", notification.Message.ToLower());
        }

        [Fact]
        public async Task TestDailySessionSyncMessageContainsSessionCountAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                NotificationsEnabled = false
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var date = DateTime.UtcNow;
            await _notificationService.SendTrainerDailySessionSyncNoticeAsync(trainer, 15, date);

            var notification = await _context.Notification.FirstOrDefaultAsync();
            Assert.NotNull(notification);
            Assert.Contains("15", notification.Message);
        }

        #endregion
    }
}

