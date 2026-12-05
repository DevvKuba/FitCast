using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface ISessionSyncService
    {
        Task<int> SyncSessionsAsync(Trainer trainer);
    }
}
