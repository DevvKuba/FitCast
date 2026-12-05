namespace FitCast.Api.Helpers
{
    public static class RateLimitPolicies
    {
        public const string Auth = "auth";

        public const string Email = "email";

        public const int AuthPermitLimit = 10;

        public static readonly TimeSpan AuthWindow = TimeSpan.FromMinutes(1);

        public const int EmailPermitLimit = 5;

        public static readonly TimeSpan EmailWindow = TimeSpan.FromMinutes(15);
    }
}
