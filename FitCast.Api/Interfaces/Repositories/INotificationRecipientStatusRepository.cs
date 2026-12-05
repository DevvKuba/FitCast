using FitCast.Api.DTOs;
using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Repositories
{
    public interface INotificationRecipientStatusRepository
    {
        Task<List<int>> GetExpiredUnreadNotificationIdsAsync();

        Task<int> GetUnreadUserNotificationCountAsync(UserBase user);

        Task MarkNotificationsAsReadAsync(List<int> notificationIds);

        Task MarkUserNotificationsAsReadAsync(int userId, List<int> notificationIds);

    }
}
