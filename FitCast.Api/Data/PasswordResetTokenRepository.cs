using FitCast.Api.Entities;
using FitCast.Api.Interfaces.Repositories;

namespace FitCast.Api.Data
{
    // no password-reset-specific queries yet - all behaviour comes from the shared
    // TokenRepository<PasswordResetToken> base
    public class PasswordResetTokenRepository(DataContext context)
        : TokenRepository<PasswordResetToken>(context), IPasswordResetTokenRepository
    {
    }
}
