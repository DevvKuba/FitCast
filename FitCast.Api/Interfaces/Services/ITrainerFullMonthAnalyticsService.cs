using FitCast.Api.DTOs;
using FitCast.Api.Entities.ML.NET_Training_Entities;
using FitCast.Api.ML.Models;

namespace FitCast.Api.Interfaces.Services
{
    public interface ITrainerFullMonthAnalyticsService
    {

        CompleteMonthTrainerAnalyticsDto GetAllAnalyticMetrics(List<TrainerDailyRevenue> allRevenueRecords);
        
        ClientMetricsDto GetClientMetrics(List<TrainerDailyRevenue> revenueRecords);

        RevenuePatternsDto GetRevenuePatterns(List<TrainerDailyRevenue> revenueRecords);

        WorktimeMetricsDto GetWorktimeMetrics(List<TrainerDailyRevenue> revenueRecords);

        ActivityPatternsDto GetActivityPatterns(List<TrainerDailyRevenue> revenueRecords);
    }
}
