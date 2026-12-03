using System.Net;
using System.Net.Http.Json;
using ClientDashboard_API.Data;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Enums;
using ClientDashboard_API_Tests.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClientDashboard_API_Tests.IntegrationTests
{
    public class NotificationWorkflowIntegrationTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public NotificationWorkflowIntegrationTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task TrainerReminderFlow_ShouldCreateNotification_AndSupportReadLifecycle()
        {
            await _factory.ResetDatabaseAsync();

            int trainerId;
            int clientId;

            using (var scope = _factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<DataContext>();

                var trainer = new Trainer
                {
                    FirstName = "notify-trainer",
                    Role = UserRole.Trainer,
                    NotificationsEnabled = false
                };

                var client = new Client
                {
                    FirstName = "notify-client",
                    Trainer = trainer,
                    CurrentBlockSession = 4,
                    TotalBlockSessions = 4,
                    IsActive = true
                };

                dbContext.Trainer.Add(trainer);
                dbContext.Client.Add(client);
                await dbContext.SaveChangesAsync();

                trainerId = trainer.Id;
                clientId = client.Id;
            }

            var trainerHttp = CreateAuthorizedClient("Trainer", trainerId);

            var sendResponse = await trainerHttp.PostAsync($"/api/Notification/SendTrainerBlockCompletionReminder?clientId={clientId}", null);
            sendResponse.EnsureSuccessStatusCode();

            using (var scope = _factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<DataContext>();

                var savedNotification = await dbContext.Notification
                    .OrderByDescending(n => n.SentAt)
                    .FirstOrDefaultAsync();

                savedNotification.Should().NotBeNull();
                savedNotification!.Audience.Should().Be(NotificationAudience.Trainer);
                savedNotification.ReminderType.Should().Be(NotificationType.TrainerBlockCompletionReminder);
            }

            var unreadBefore = await trainerHttp.GetFromJsonAsync<ApiResponseDto<int?>>($"/api/Notification/gatherUnreadUserNotificationCount?userId={trainerId}");
            unreadBefore.Should().NotBeNull();
            unreadBefore!.Success.Should().BeTrue();
            unreadBefore.Data.Should().Be(1);

            int notificationId;
            using (var scope = _factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<DataContext>();
                notificationId = await dbContext.Notification.Select(n => n.Id).SingleAsync();
            }

            var markReadBody = new NotificationReadStatusDto
            {
                UserId = trainerId,
                NotificationIds = [notificationId]
            };

            var markReadResponse = await trainerHttp.PutAsJsonAsync("/api/Notification/markNotificationsAsRead", markReadBody);
            markReadResponse.EnsureSuccessStatusCode();

            var unreadAfter = await trainerHttp.GetFromJsonAsync<ApiResponseDto<int?>>($"/api/Notification/gatherUnreadUserNotificationCount?userId={trainerId}");
            unreadAfter.Should().NotBeNull();
            unreadAfter!.Data.Should().Be(0);

            using (var scope = _factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<DataContext>();

                var trainerStatus = await dbContext.NotificationRecipientStatuses
                    .SingleAsync(s => s.UserId == trainerId && s.NotificationId == notificationId);

                trainerStatus.IsRead.Should().BeTrue();
                trainerStatus.ReadAt.Should().NotBeNull();
            }
        }

        [Fact]
        public async Task GatherLatestNotifications_ShouldReturnOnlyEachTrainersOwnNotifications()
        {
            await _factory.ResetDatabaseAsync();

            int trainerId;
            int otherTrainerId;
            int clientId;
            int otherClientId;

            using (var scope = _factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<DataContext>();

                var trainer = new Trainer { FirstName = "first-trainer", Role = UserRole.Trainer };
                var otherTrainer = new Trainer { FirstName = "second-trainer", Role = UserRole.Trainer };
                var client = new Client
                {
                    FirstName = "first-client",
                    Trainer = trainer,
                    CurrentBlockSession = 2,
                    TotalBlockSessions = 4,
                    IsActive = true
                };
                var otherClient = new Client
                {
                    FirstName = "second-client",
                    Trainer = otherTrainer,
                    CurrentBlockSession = 2,
                    TotalBlockSessions = 4,
                    IsActive = true
                };

                dbContext.Trainer.AddRange(trainer, otherTrainer);
                dbContext.Client.AddRange(client, otherClient);
                await dbContext.SaveChangesAsync();

                trainerId = trainer.Id;
                otherTrainerId = otherTrainer.Id;
                clientId = client.Id;
                otherClientId = otherClient.Id;
            }

            var trainerHttp = CreateAuthorizedClient("Trainer", trainerId);
            var otherTrainerHttp = CreateAuthorizedClient("Trainer", otherTrainerId);
            (await trainerHttp.PostAsync($"/api/Notification/SendTrainerBlockCompletionReminder?clientId={clientId}", null)).EnsureSuccessStatusCode();
            (await otherTrainerHttp.PostAsync($"/api/Notification/SendTrainerBlockCompletionReminder?clientId={otherClientId}", null)).EnsureSuccessStatusCode();

            var trainerLatest = await trainerHttp.GetFromJsonAsync<ApiResponseDto<List<Notification>>>($"/api/Notification/gatherLatestUserNotifications?userId={trainerId}");
            trainerLatest.Should().NotBeNull();
            trainerLatest!.Success.Should().BeTrue();
            trainerLatest.Data.Should().ContainSingle(n => n.TrainerId == trainerId);

            var otherTrainerLatest = await otherTrainerHttp.GetFromJsonAsync<ApiResponseDto<List<Notification>>>($"/api/Notification/gatherLatestUserNotifications?userId={otherTrainerId}");
            otherTrainerLatest.Should().NotBeNull();
            otherTrainerLatest!.Success.Should().BeTrue();
            otherTrainerLatest.Data.Should().ContainSingle(n => n.TrainerId == otherTrainerId);
        }

        [Fact]
        public async Task TrainerReminderFlow_ShouldReturnForbidden_WhenClientBelongsToAnotherTrainer()
        {
            await _factory.ResetDatabaseAsync();

            int otherTrainerId;
            int clientId;

            using (var scope = _factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<DataContext>();

                var owningTrainer = new Trainer { FirstName = "owning-trainer", Role = UserRole.Trainer };
                var otherTrainer = new Trainer { FirstName = "other-trainer", Role = UserRole.Trainer };

                var client = new Client
                {
                    FirstName = "not-yours-client",
                    Trainer = owningTrainer,
                    CurrentBlockSession = 4,
                    TotalBlockSessions = 4,
                    IsActive = true
                };

                dbContext.Trainer.AddRange(owningTrainer, otherTrainer);
                dbContext.Client.Add(client);
                await dbContext.SaveChangesAsync();

                otherTrainerId = otherTrainer.Id;
                clientId = client.Id;
            }

            var otherTrainerHttp = CreateAuthorizedClient("Trainer", otherTrainerId);

            var sendResponse = await otherTrainerHttp.PostAsync($"/api/Notification/SendTrainerBlockCompletionReminder?clientId={clientId}", null);

            sendResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            using (var scope = _factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<DataContext>();

                var notifications = await dbContext.Notification.ToListAsync();
                notifications.Should().BeEmpty();
            }
        }

        private HttpClient CreateAuthorizedClient(string role, int userId)
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Add("X-Test-Role", role);
            client.DefaultRequestHeaders.Add("X-Test-UserId", userId.ToString());
            return client;
        }
    }
}
