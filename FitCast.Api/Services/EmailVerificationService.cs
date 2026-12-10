using FitCast.Api.Data;
using FitCast.Api.Entities;
using FitCast.Api.Helpers;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Services;
using FitCast.Api.Interfaces.Helpers;
using FluentEmail.Core;

namespace FitCast.Api.Services
{
    public class EmailVerificationService(IUnitOfWork unitOfWork, IEmailVerificationLinkFactory linkFactory, IFluentEmail fluentEmail) : IEmailVerificationService
    {
        public async Task CreateAndSendVerificationEmailAsync(Trainer trainer)
        {
            DateTime currentTime = DateTime.UtcNow;
            var rawToken = TokenGenerator.GenerateToken();

            var verificationToken = new EmailVerificationToken
            {
                TrainerId = trainer.Id,
                TokenHash = TokenGenerator.HashToken(rawToken),
                CreatedOnUtc = currentTime,
                ExpiresOnUtc = currentTime.AddDays(1)
            };

            await unitOfWork.EmailVerificationTokenRepository.AddTokenAsync(verificationToken);
            await unitOfWork.Complete();

            string verificationLink = linkFactory.Create(rawToken);

            //email verification
            await fluentEmail
                .To(trainer.Email)
                .Subject(BrandedEmailHelper.VerificationSubject)
                .Body(BrandedEmailHelper.BuildVerificationEmail(trainer.FirstName, verificationLink), isHtml: true)
                .SendAsync();

            // references https://www.youtube.com/watch?v=KtCjH-1iCIk as part of email verification flow
        }
    }
}
