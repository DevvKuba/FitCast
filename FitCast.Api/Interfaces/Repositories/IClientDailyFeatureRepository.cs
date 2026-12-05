using FitCast.Api.DTOs;

namespace FitCast.Api.Interfaces.Repositories
{
    public interface IClientDailyFeatureRepository
    {
        Task AddNewRecordAsync(ClientDailyDataAddDto clientData);
    }
}
