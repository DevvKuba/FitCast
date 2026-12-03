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
    // Fake message service for testing
    public class FakeMessageService : IMessageService
    {
        private readonly List<string> _sentMessages = new();
        private readonly List<(Trainer Trainer, string Message)> _smsCalls = new();

        public List<string> SentMessages => _sentMessages;
        public List<(Trainer Trainer, string Message)> SmsCalls => _smsCalls;

        public void InitialiseBaseTwillioClient()
        {
            // Fake implementation - no actual Twilio client needed for tests
        }

        public void PipelineClientBlockCompletionReminder(string clientName)
        {
            // Fake implementation for pipeline reminders
            _sentMessages.Add($"Pipeline reminder for client: {clientName}");
        }

        public void SendSMSMessage(Trainer trainer, string senderPhoneNumber, string message)
        {
            // Simulate sending SMS by storing the message
            _sentMessages.Add($"SMS to {trainer.PhoneNumber}: {message}");
            _smsCalls.Add((trainer, message));
        }
    }

    public class NotificationServiceTests
    {
        private readonly DataContext _context;
        private readonly UnitOfWork _unitOfWork;
        private readonly FakeMessageService _fakeMessageService;
        private readonly NotificationService _notificationService;

        public NotificationServiceTests()
        {
            var testUnitOfWork = new TestUnitOfWork();
            _context = testUnitOfWork.context;
            _unitOfWork = testUnitOfWork.unitOfWork;

            _fakeMessageService = new FakeMessageService();
            _notificationService = new NotificationService(_unitOfWork, _fakeMessageService);

            // Set environment variable for tests
            Environment.SetEnvironmentVariable("SENDER_PHONE_NUMBER", "+1234567890");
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
        public async Task TestSendTrainerBlockReminderSendsSMSWhenEnabledAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                PhoneNumber = "+1234567890",
                NotificationsEnabled = true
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
            Assert.Single(_fakeMessageService.SentMessages);

            var notifications = await _context.Notification.ToListAsync();
            Assert.Single(notifications);
            Assert.Equal(CommunicationType.Sms, notifications[0].SentThrough);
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
        public async Task TestSendTrainerPendingPaymentAlertSendsSMSWhenEnabledAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                PhoneNumber = "+1234567890",
                NotificationsEnabled = true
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
            Assert.Single(_fakeMessageService.SentMessages);

            var notifications = await _context.Notification.ToListAsync();
            Assert.Single(notifications);
            Assert.Equal(CommunicationType.Sms, notifications[0].SentThrough);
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
        public async Task TestSendTrainerDailySessionSyncNoticeSendsSMSWhenEnabledAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                PhoneNumber = "+1234567890",
                NotificationsEnabled = true
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var date = DateTime.UtcNow;
            var result = await _notificationService.SendTrainerDailySessionSyncNoticeAsync(trainer, 10, date);

            Assert.NotNull(result);
            Assert.True(result.Success);
            Assert.Single(_fakeMessageService.SentMessages);

            var notifications = await _context.Notification.ToListAsync();
            Assert.Single(notifications);
            Assert.Equal(CommunicationType.Sms, notifications[0].SentThrough);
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

        #region SMS Recipient Tests

        [Fact]
        public async Task TestSendTrainerBlockReminderSendsSMSToTrainerAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer,
                PhoneNumber = "+1111111111",
                NotificationsEnabled = true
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

            Assert.True(result.Success);
            Assert.Single(_fakeMessageService.SmsCalls);

            var call = _fakeMessageService.SmsCalls[0];
            Assert.Equal(trainer.Id, call.Trainer.Id);
        }

        #endregion
    }
}

