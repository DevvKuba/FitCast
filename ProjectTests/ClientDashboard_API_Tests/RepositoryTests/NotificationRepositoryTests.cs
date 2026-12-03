using AutoMapper;
using ClientDashboard_API.Data;
using ClientDashboard_API.Dto_s;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Enums;
using ClientDashboard_API.Helpers;
using ClientDashboard_API.Interfaces.Helpers;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace ClientDashboard_API_Tests.RepositoryTests
{
    public class NotificationRepositoryTests
    {
        private readonly DataContext _context;
        private readonly NotificationRepository _notificationRepository;
        private readonly UnitOfWork _unitOfWork;

        public NotificationRepositoryTests()
        {
            var testUnitOfWork = new TestUnitOfWork();
            _context = testUnitOfWork.context;
            _notificationRepository = testUnitOfWork.notificationRepository;
            _unitOfWork = testUnitOfWork.unitOfWork;
        }

        [Fact]
        public async Task TestAddNotificationWithClientAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer
            };
            var client = new Client
            {
                FirstName = "rob",
                CurrentBlockSession = 1,
                TotalBlockSessions = 4,
                Workouts = []
            };
            await _context.Trainer.AddAsync(trainer);
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            await _notificationRepository.AddNotificationAsync(
                trainer.Id,
                client.Id,
                "Test notification message",
                NotificationType.TrainerBlockCompletionReminder,
                CommunicationType.Email,
                NotificationAudience.Trainer
            );
            await _unitOfWork.Complete();

            var savedNotification = await _context.Notification.Include(n => n.RecipientStatuses).FirstOrDefaultAsync();

            Assert.NotNull(savedNotification);
            Assert.Equal(trainer.Id, savedNotification.TrainerId);
            Assert.Equal(client.Id, savedNotification.ClientId);
            Assert.Equal(trainer.Id, Assert.Single(savedNotification.RecipientStatuses).UserId);
            Assert.Equal("Test notification message", savedNotification.Message);
            Assert.Equal(NotificationType.TrainerBlockCompletionReminder, savedNotification.ReminderType);
            Assert.Equal(CommunicationType.Email, savedNotification.SentThrough);
            Assert.Equal(NotificationAudience.Trainer, savedNotification.Audience);
            Assert.True(savedNotification.SentAt <= DateTime.UtcNow);
            Assert.True(savedNotification.SentAt >= DateTime.UtcNow.AddSeconds(-5));
        }

        [Fact]
        public async Task TestAddNotificationWithoutClientAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            await _notificationRepository.AddNotificationAsync(
                trainer.Id,
                null,
                "General notification",
                NotificationType.NewClientConfigurationReminder,
                CommunicationType.Sms,
                NotificationAudience.Trainer
            );
            await _unitOfWork.Complete();

            var savedNotification = await _context.Notification.FirstOrDefaultAsync();

            Assert.NotNull(savedNotification);
            Assert.Equal(trainer.Id, savedNotification.TrainerId);
            Assert.Null(savedNotification.ClientId);
            Assert.Equal("General notification", savedNotification.Message);
            Assert.Equal(NotificationType.NewClientConfigurationReminder, savedNotification.ReminderType);
            Assert.Equal(CommunicationType.Sms, savedNotification.SentThrough);
            Assert.Equal(NotificationAudience.Trainer, savedNotification.Audience);
        }

        [Fact]
        public async Task TestDeleteNotificationAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Role = UserRole.Trainer
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var notification = new Notification
            {
                TrainerId = trainer.Id,
                ClientId = null,
                Message = "Test message",
                ReminderType = NotificationType.TrainerBlockCompletionReminder,
                SentThrough = CommunicationType.Email,
                Audience = NotificationAudience.Trainer,
                SentAt = DateTime.UtcNow
            };
            await _context.Notification.AddAsync(notification);
            await _unitOfWork.Complete();

            _notificationRepository.DeleteNotification(notification);
            await _unitOfWork.Complete();

            Assert.False(_context.Notification.Any());
        }

        [Fact]
        public async Task TestReturnLatestUserNotifications_CapsAtTenAndOrdersByMostRecentFirst()
        {
            var trainer = new Trainer { FirstName = "john", Surname = "doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var baseTime = DateTime.UtcNow;
            for (int i = 0; i < 12; i++)
            {
                var notification = new Notification
                {
                    TrainerId = trainer.Id,
                    Message = $"Notification {i}",
                    ReminderType = NotificationType.NewClientConfigurationReminder,
                    SentThrough = CommunicationType.InApp,
                    Audience = NotificationAudience.Trainer,
                    SentAt = baseTime.AddMinutes(-i)
                };
                notification.RecipientStatuses.Add(new NotificationRecipientStatus { UserId = trainer.Id, IsRead = false });
                await _context.Notification.AddAsync(notification);
            }
            await _unitOfWork.Complete();

            var latest = await _notificationRepository.ReturnLatestUserNotificationDtosAsync(trainer);

            Assert.Equal(10, latest.Count);
            Assert.Equal("Notification 0", latest.First().Message);
            Assert.Equal("Notification 9", latest.Last().Message);
            for (int i = 0; i < latest.Count - 1; i++)
            {
                Assert.True(latest[i].SentAt >= latest[i + 1].SentAt);
            }
        }

        [Fact]
        public async Task TestReturnAllUserNotifications_ReturnsAllRecordsWithoutCap()
        {
            var trainer = new Trainer { FirstName = "john", Surname = "doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var baseTime = DateTime.UtcNow;
            for (int i = 0; i < 12; i++)
            {
                var notification = new Notification
                {
                    TrainerId = trainer.Id,
                    Message = $"Notification {i}",
                    ReminderType = NotificationType.NewClientConfigurationReminder,
                    SentThrough = CommunicationType.InApp,
                    Audience = NotificationAudience.Trainer,
                    SentAt = baseTime.AddMinutes(-i)
                };
                notification.RecipientStatuses.Add(new NotificationRecipientStatus { UserId = trainer.Id, IsRead = false });
                await _context.Notification.AddAsync(notification);
            }
            await _unitOfWork.Complete();

            var all = await _notificationRepository.ReturnAllUserNotificationDtosAsync(trainer);

            Assert.Equal(12, all.Count);
            Assert.Equal("Notification 0", all.First().Message);
        }

        [Fact]
        public async Task TestBuildUserNotificationQuery_TrainerOnlySeesOwnNotifications()
        {
            var trainer = new Trainer { FirstName = "john", Surname = "doe", Role = UserRole.Trainer };
            var otherTrainer = new Trainer { FirstName = "jane", Surname = "smith", Role = UserRole.Trainer };
            await _context.Trainer.AddRangeAsync(trainer, otherTrainer);
            await _unitOfWork.Complete();

            // Belongs to the trainer -- should be visible.
            var ownNotification = new Notification
            {
                TrainerId = trainer.Id,
                Message = "Own",
                ReminderType = NotificationType.NewClientConfigurationReminder,
                SentThrough = CommunicationType.InApp,
                Audience = NotificationAudience.Trainer,
                SentAt = DateTime.UtcNow
            };
            ownNotification.RecipientStatuses.Add(new NotificationRecipientStatus { UserId = trainer.Id, IsRead = false });

            // Belongs to a different trainer entirely -- should NOT be visible.
            var otherTrainerNotification = new Notification
            {
                TrainerId = otherTrainer.Id,
                Message = "Other trainer's",
                ReminderType = NotificationType.NewClientConfigurationReminder,
                SentThrough = CommunicationType.InApp,
                Audience = NotificationAudience.Trainer,
                SentAt = DateTime.UtcNow
            };
            otherTrainerNotification.RecipientStatuses.Add(new NotificationRecipientStatus { UserId = otherTrainer.Id, IsRead = false });

            await _context.Notification.AddRangeAsync(ownNotification, otherTrainerNotification);
            await _unitOfWork.Complete();

            var result = await _notificationRepository.ReturnAllUserNotificationDtosAsync(trainer);

            Assert.Single(result);
            Assert.Equal("Own", result.Single().Message);
        }

        [Fact]
        public async Task TestBuildUserNotificationQuery_IsReadReflectsRequestingUsersOwnStatus()
        {
            // Regression test: BuildUserNotificationQuery used to resolve IsRead via
            // RecipientStatuses.First(s => s.NotificationId == n.Id), which had no UserId filter and
            // could non-deterministically surface the OTHER recipient's read state on a shared notification.
            var trainer = new Trainer { FirstName = "john", Surname = "doe", Role = UserRole.Trainer };
            var otherTrainer = new Trainer { FirstName = "jane", Surname = "smith", Role = UserRole.Trainer };
            await _context.Trainer.AddRangeAsync(trainer, otherTrainer);
            await _unitOfWork.Complete();

            var sharedNotification = new Notification
            {
                TrainerId = trainer.Id,
                Message = "Shared notification",
                ReminderType = NotificationType.TrainerBlockCompletionReminder,
                SentThrough = CommunicationType.Sms,
                Audience = NotificationAudience.Trainer,
                SentAt = DateTime.UtcNow
            };
            sharedNotification.RecipientStatuses.Add(new NotificationRecipientStatus { UserId = otherTrainer.Id, IsRead = false });
            sharedNotification.RecipientStatuses.Add(new NotificationRecipientStatus { UserId = trainer.Id, IsRead = false });
            await _context.Notification.AddAsync(sharedNotification);
            await _unitOfWork.Complete();

            var notification = await _context.Notification.Include(n => n.RecipientStatuses).SingleAsync();
            var trainerStatus = notification.RecipientStatuses.Single(s => s.UserId == trainer.Id);
            var otherStatus = notification.RecipientStatuses.Single(s => s.UserId == otherTrainer.Id);

            // The other recipient has read it, trainer has not -- the trainer's own view must still show unread.
            otherStatus.IsRead = true;
            trainerStatus.IsRead = false;
            await _unitOfWork.Complete();

            var beforeTrainerReads = await _notificationRepository.ReturnLatestUserNotificationDtosAsync(trainer);
            Assert.False(beforeTrainerReads.Single().IsRead);

            // Flip: trainer has now read it, the other recipient has not.
            trainerStatus.IsRead = true;
            otherStatus.IsRead = false;
            await _unitOfWork.Complete();

            var afterTrainerReads = await _notificationRepository.ReturnLatestUserNotificationDtosAsync(trainer);
            Assert.True(afterTrainerReads.Single().IsRead);
        }
    }
}

