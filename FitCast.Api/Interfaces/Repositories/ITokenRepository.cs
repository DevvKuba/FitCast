using FitCast.Api.Entities;
using FitCast.Api.Helpers;

namespace FitCast.Api.Interfaces.Repositories
{
    public interface ITokenRepository<TToken> where TToken : TokenBase
    {
        Task<TToken?> GetTokenByIdAsync(int tokenId);

        Task<TToken?> GetTokenByTokenHashAsync(string tokenHash);

        Task<List<TToken>> GetAllExpiredOrConsumedTokensAsync();

        Task AddTokenAsync(TToken token);

        void RemoveToken(TToken token);
    }
}
