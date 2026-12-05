namespace FitCast.Api.Interfaces.Helpers
{
    public interface IVerifyEmail
    {
        Task<bool> Handle(int tokenId);
    }
}
