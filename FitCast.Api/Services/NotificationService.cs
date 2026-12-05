using FitCast.Api.DTOs;
using FitCast.Api.Entities;
using FitCast.Api.Helpers;
using FitCast.Api.Helpers.Messages;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Services;

namespace FitCast.Api.Services
{
    public class NotificationService(IUnitOfWork unitOfWork) : INotificationService
    {
        public async Task<ApiResponseDto<string>> SendTrainerBlockReminderAsync(int trainerId, int clientId)
        {
            Trainer? trainer = await unitOfWork.TrainerRepository.GetTrainerWithClientsByIdAsync(trainerId);

            if (trainer == null)
            {
                return new ApiResponseDto<string> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false };
            }

            Client? client = await unitOfWork.ClientRepository.GetClientByIdAsync(clientId);

            if (client == null)
            {
                return new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false };
            }

            var reminderType = Enums.NotificationType.TrainerBlockCompletionReminder;
            var notificationMessage = NotificationMessageHelper.GetMessage(reminderType, trainer, client);

            await unitOfWork.NotificationRepository.AddNotificationAsync(trainerId, clientId, notificationMessage, reminderType, Enums.CommunicationType.InApp, Enums.NotificationAudience.Trainer);

            if (!await unitOfWork.Complete())
            {
                return new ApiResponseDto<string> { Data = null, Message = NotificationMessages.ReminderSaveFailed, Success = false };
            }
            return new ApiResponseDto<string> { Data = trainer.FirstName, Message = NotificationMessages.ReminderSaved, Success = true };
        }

        public async Task<ApiResponseDto<string>> SendTrainerPendingPaymentAlertAsync(int trainerId, int clientId)
        {
            Trainer? trainer = await unitOfWork.TrainerRepository.GetTrainerWithClientsByIdAsync(trainerId);

            if (trainer == null)
            {
                return new ApiResponseDto<string> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false };
            }

            Client? client = await unitOfWork.ClientRepository.GetClientByIdAsync(clientId);

            if (client == null)
            {
                return new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false };
            }

            var reminderType = Enums.NotificationType.PendingPaymentCreatedAlert;

            var notificationMessage = NotificationMessageHelper.GetMessage(reminderType, trainer, client);

            await unitOfWork.NotificationRepository.AddNotificationAsync(trainerId, clientId, notificationMessage, reminderType, Enums.CommunicationType.InApp, Enums.NotificationAudience.Trainer);

            if (!await unitOfWork.Complete())
            {
                return new ApiResponseDto<string> { Data = null, Message = NotificationMessages.ReminderSaveFailed, Success = false };
            }
            return new ApiResponseDto<string> { Data = null, Message = NotificationMessages.ReminderSaved, Success = true };
        }

        public async Task<ApiResponseDto<string>> SendTrainerDailySessionSyncNoticeAsync(Trainer trainer, int syncedCount, DateTime date)
        {
            var reminderType = Enums.NotificationType.DailySessionSyncNotification;

            var notificationMessage = NotificationMessageHelper.GetDailySessionSyncMessage(syncedCount, date);

            await unitOfWork.NotificationRepository.AddNotificationAsync(trainer.Id, null, notificationMessage, reminderType, Enums.CommunicationType.InApp, Enums.NotificationAudience.Trainer);

            if (!await unitOfWork.Complete())
            {
                return new ApiResponseDto<string> { Data = null, Message = NotificationMessages.ReminderSaveFailed, Success = false };
            }
            return new ApiResponseDto<string> { Data = null, Message = NotificationMessages.ReminderSaved, Success = true };
        }


        public async Task<ApiResponseDto<string>> SendQuickAddTrainerReminderAsync(Trainer trainer, Client client, DateTime date)
        {
            var reminderType = Enums.NotificationType.QuickAddWorkoutReminder;

            var notificationMessage = NotificationMessageHelper.GetMessage(reminderType, trainer, client);

            await unitOfWork.NotificationRepository.AddNotificationAsync(trainer.Id, null, notificationMessage, reminderType, Enums.CommunicationType.InApp, Enums.NotificationAudience.Trainer);

            if (!await unitOfWork.Complete())
            {
                return new ApiResponseDto<string> { Data = null, Message = NotificationMessages.ReminderSaveFailed, Success = false };
            }
            return new ApiResponseDto<string> { Data = null, Message = NotificationMessages.ReminderSaved, Success = true };
        }
    }
}

