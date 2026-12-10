using FitCast.Api.Entities;
using FitCast.Api.Helpers;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Services;
using FitCast.Api.Interfaces.Helpers;
using FluentEmail.Core;
using System.Security.Cryptography;

namespace FitCast.Api.Services
{
    public class PasswordResetService(IUnitOfWork unitOfWork, IPasswordResetLinkFactory linkFactory, IFluentEmail fluentEmail) : IPasswordResetService
    {
        public async Task CreateAndSendPasswordResetEmailAsync(UserBase user)
        {
            DateTime currentTime = DateTime.UtcNow;
            var rawToken = TokenGenerator.GenerateToken();

            var passwordResetToken = new PasswordResetToken
            {
                TokenHash = TokenGenerator.HashToken(rawToken),
                CreatedOnUtc = currentTime,
                ExpiresOnUtc = currentTime.AddDays(1),
                UserId = user.Id
            };

            await unitOfWork.PasswordResetTokenRepository.AddTokenAsync(passwordResetToken);
            await unitOfWork.Complete();

            string resetRedirectionLink = linkFactory.Create(rawToken);

            await fluentEmail
               .To(user.Email)
               .Subject(BrandedEmailHelper.PasswordResetSubject)
               .Body(BrandedEmailHelper.BuildPasswordResetEmail(user.FirstName, resetRedirectionLink), isHtml: true)
               .SendAsync();
        }
    }
}
