using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Helpers
{
    public interface IPasswordResetLinkFactory
    {
        string Create(string rawToken);
    }
}
