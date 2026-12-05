using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface IEmailVerificationService
    {
        Task CreateAndSendVerificationEmailAsync(Trainer trainer);
    }
}
