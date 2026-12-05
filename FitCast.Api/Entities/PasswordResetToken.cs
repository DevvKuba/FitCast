using FitCast.Api.Helpers;

namespace FitCast.Api.Entities
{
    public class PasswordResetToken : TokenBase
    {
        public int UserId { get; set; }

        public UserBase? User { get; set; } = null;
    }
}
