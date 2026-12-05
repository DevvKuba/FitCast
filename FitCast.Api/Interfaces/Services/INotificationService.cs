using FitCast.Api.DTOs;
using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface INotificationService
    {
        Task<ApiResponseDto<string>> SendTrainerBlockReminderAsync(int trainerId, int clientId);

        Task<ApiResponseDto<string>> SendTrainerPendingPaymentAlertAsync(int trainerId, int clientId);

        Task<ApiResponseDto<string>> SendTrainerDailySessionSyncNoticeAsync(Trainer trainer, int syncedCount, DateTime date);

        Task<ApiResponseDto<string>> SendQuickAddTrainerReminderAsync(Trainer trainer, Client client, DateTime date);
    }
}
