using FitCast.Api.Entities;
using System.Runtime.CompilerServices;

namespace FitCast.Api.Interfaces.Repositories
{
    public interface IUserRepository
    {
        Task<UserBase?> GetUserByIdAsync(int id);

        Task<UserBase?> GetUserByEmailAsync(string email);

        Task<UserBase?> GetUserByPasswordResetTokenAsync(int tokenId);

        void ChangeUserPassword(UserBase user, string newPassword);
    }
}
