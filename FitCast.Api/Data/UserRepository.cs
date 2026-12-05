using FitCast.Api.Entities;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Helpers;
using Microsoft.EntityFrameworkCore;

namespace FitCast.Api.Data
{
    public class UserRepository(DataContext context, IPasswordHasher passwordHasher) : IUserRepository
    {
        public async Task<UserBase?> GetUserByIdAsync(int id)
        {
            return await context.Users.Where(u => u.Id == id).FirstOrDefaultAsync();
        }

        public async Task<UserBase?> GetUserByEmailAsync(string email)
        {
            return await context.Users.Where(u => u.Email == email).FirstOrDefaultAsync();
        }

        public async Task<UserBase?> GetUserByPasswordResetTokenAsync(int tokenId)
        {
            var token = await context.PasswordResetToken.Where(p => p.Id == tokenId).Include(p => p.User).FirstOrDefaultAsync();
            var user = token != null ? token.User : null;
            return user;
        }

        public void ChangeUserPassword(UserBase user, string newPassword)
        {
            user.PasswordHash = passwordHasher.Hash(newPassword);
        }
    }
}
