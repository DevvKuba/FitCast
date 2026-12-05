using FitCast.Api.Enums;

namespace FitCast.Api.Records
{
    public record WeeklyActivityPattern(Weekdays day, int totalSessions, double multiplier);

    public record WeeklySessionsCount(Weekdays day, int totalSessions);

    public record PaymentTotals(decimal Collected, decimal Outstanding);
}
