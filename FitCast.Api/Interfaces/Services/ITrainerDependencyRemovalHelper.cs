using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface ITrainerDependencyRemovalHelper
    {
        Task RemoveAllTrainerAssociatedDependenciesAsync(Trainer trainer);
    }
}
