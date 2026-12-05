using FitCast.Api.DTOs;
using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface IAutoPaymentCreationService
    {
        Task<ApiResponseDto<string>> CreatePendingPaymentAsync(Trainer trainer, Client client);
    }
}
