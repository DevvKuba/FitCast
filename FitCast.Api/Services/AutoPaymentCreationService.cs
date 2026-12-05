using FitCast.Api.DTOs;
using FitCast.Api.Entities;
using FitCast.Api.Helpers;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Services;

namespace FitCast.Api.Services
{
    public class AutoPaymentCreationService(IUnitOfWork unitOfWork) : IAutoPaymentCreationService
    {
        public async Task<ApiResponseDto<string>> CreatePendingPaymentAsync(Trainer trainer, Client client)
        {
            var blockPrice = client.TotalBlockSessions * trainer.AverageSessionPrice;
            await unitOfWork.PaymentRepository.AddNewPaymentAsync(trainer, client, client.TotalBlockSessions ?? 0, blockPrice ?? 0m, TrainerLocalDateHelper.GetToday(trainer.TimeZoneId, DateTime.UtcNow), false);
            
            if(!await unitOfWork.Complete())
            {
                return new ApiResponseDto<string> { Data = null, Message = $"Did not succeed when creating pending payment for client: {client.FirstName}", Success = false };
            }
            return new ApiResponseDto<string> { Data = null, Message = $"Successfully created payment for {client.FirstName}", Success = true };
        }
    }
}
