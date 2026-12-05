using FitCast.Api.DTOs;
using FitCast.Api.Entities;
using FitCast.Api.Interfaces.Services;
using FitCast.Api.Interfaces.Helpers;
using FitCast.Api.Services;

namespace FitCast.Api.Helpers
{
    public class ClientBlockTerminationHelper(INotificationService notificationService, IAutoPaymentCreationService autoPaymentService) : IClientBlockTerminationHelper
    {
        public async Task<ApiResponseDto<string>> CreateAllAdequateEntityReminderAsync(Client client)
        {
            if (client.Trainer is not null)
            {
                await notificationService.SendTrainerBlockReminderAsync((int)client.TrainerId!, client.Id);

                if (client.Trainer.AutoPaymentSetting)
                {
                   await autoPaymentService.CreatePendingPaymentAsync(client.Trainer, client);

                   await notificationService.SendTrainerPendingPaymentAlertAsync(client.Trainer.Id, client.Id);
                }
            }
            return new ApiResponseDto<string> { Data = null, Message = "process finalised without any processing errors", Success = true};
        }


    }
}
