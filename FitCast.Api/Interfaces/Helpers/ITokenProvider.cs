using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Helpers
{
    public interface ITokenProvider
    {
        string Create(UserBase user);
    }
}
