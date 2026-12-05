using FitCast.Api.Entities;
using FitCast.Api.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FitCast.Api.Data
{
    public class EmailVerificationTokenRepository(DataContext context)
        : TokenRepository<EmailVerificationToken>(context), IEmailVerificationTokenRepository
    {
        public async Task<EmailVerificationToken?> GetTokenByIdWithTrainerAsync(int tokenId)
        {
            var token = await Entities
                .Where(t => t.Id == tokenId)
                .Include(t => t.Trainer)
                .FirstOrDefaultAsync();
            return token;
        }
    }
}
