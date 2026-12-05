using FitCast.Api.DTOs;
using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Helpers
{
    public interface IClientBlockTerminationHelper
    {
        Task<ApiResponseDto<string>> CreateAllAdequateEntityReminderAsync(Client client);
    }
}
