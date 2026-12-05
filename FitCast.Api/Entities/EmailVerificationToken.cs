using FitCast.Api.Helpers;

namespace FitCast.Api.Entities
{
    public class EmailVerificationToken : TokenBase
    {
        public int TrainerId { get; set; }

        public Trainer? Trainer { get; set; } = null;
    }
}
