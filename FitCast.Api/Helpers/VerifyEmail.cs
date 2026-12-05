using FitCast.Api.Data;
using FitCast.Api.Entities;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Helpers;
using Microsoft.EntityFrameworkCore;

namespace FitCast.Api.Helpers
{
    internal sealed class VerifyEmail(IUnitOfWork unitOfWork) : IVerifyEmail
    {
        public async Task<bool> Handle(int tokenId)
        {
            EmailVerificationToken? token = await unitOfWork.EmailVerificationTokenRepository.GetTokenByIdWithTrainerAsync(tokenId);

            if (token is null || token.ExpiresOnUtc < DateTime.UtcNow || token.Trainer!.EmailVerified)
            {
                return false;
            }

            token.Trainer.EmailVerified = true;

            token.Consume();

            await unitOfWork.Complete();

            return true;
        } 
    }
}
