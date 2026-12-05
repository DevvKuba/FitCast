using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface IPasswordResetService
    {
        Task CreateAndSendPasswordResetEmailAsync(UserBase user);
    }
}
