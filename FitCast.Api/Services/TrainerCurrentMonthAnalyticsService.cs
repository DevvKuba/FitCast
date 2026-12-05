using FitCast.Api.DTOs;
using FitCast.Api.Entities.ML.NET_Training_Entities;
using FitCast.Api.Helpers;
using FitCast.Api.Interfaces.Services;

namespace FitCast.Api.Services
{
    public class TrainerCurrentMonthAnalyticsService : ITrainerCurrentMonthAnalyticsService
    {
        public CurrentMonthTrainerAnalyticsDto GetCurrentMonthsAnalyticMetrics(List<TrainerDailyRevenue> currentRevenueRecords)
        {
            var baseClients = (int)Math.Round(currentRevenueRecords.Average(r => r.ActiveClients));

            var totalClientSessions = currentRevenueRecords.Sum(r => r.SessionsToday);

            var totalRevenue = currentRevenueRecords.Sum(r => r.RevenueToday);

            var totalWorktimeMinutes = currentRevenueRecords.Sum(r => r.TotalSessionDuration);

            var workingDays = currentRevenueRecords.Count(r => r.SessionsToday > 0);
            var averageDailyRevenue = workingDays == 0 ? 0m : Math.Round(totalRevenue / workingDays, 2);

            var weeklySessionCounts = WeekdayActivityPatternHelper.GetNumberOfSessionsForWeekdays(currentRevenueRecords);

            return new CurrentMonthTrainerAnalyticsDto
            {
                BaseClients = baseClients,
                MonthlyClientSessions = totalClientSessions,
                TotalRevenue = totalRevenue,
                TotalWorktimeMinutes = totalWorktimeMinutes,
                RevenuePerWorkingDay = averageDailyRevenue,
                WeeklySessionsCounts = weeklySessionCounts
            };
        }
    }
}
