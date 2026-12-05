using FitCast.Api.Entities;
using FitCast.Api.Interfaces.Helpers;

namespace FitCast.Api.Helpers
{
    internal sealed class EmailVerificationLinkFactory(IHttpContextAccessor httpContextAccessor, LinkGenerator linkGenerator) : IEmailVerificationLinkFactory
    {
        public string Create(string rawToken)
        {
            string? verificationLink = linkGenerator.GetUriByName(
                httpContextAccessor.HttpContext!,
                "VerifyEmail",
                new { rawStringToken = rawToken });

            return verificationLink ?? throw new Exception("Could not create email verification link");
        }
    }
}
