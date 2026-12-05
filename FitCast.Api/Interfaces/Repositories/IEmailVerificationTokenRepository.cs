using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Repositories
{
    public interface IEmailVerificationTokenRepository : ITokenRepository<EmailVerificationToken>
    {
        Task<EmailVerificationToken?> GetTokenByIdWithTrainerAsync(int tokenId);
    }
}
