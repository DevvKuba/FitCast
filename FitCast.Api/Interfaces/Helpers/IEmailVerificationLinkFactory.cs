using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Helpers
{
    public interface IEmailVerificationLinkFactory
    {
        string Create(string rawToken);
    }
}
