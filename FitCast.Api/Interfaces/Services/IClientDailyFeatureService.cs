using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface IClientDailyFeatureService
    {
        Task ExecuteClientDailyGatheringAsync(Client client);
    }
}
