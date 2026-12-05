using FitCast.Api.DTOs;
using FitCast.Api.Entities.ML.NET_Training_Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface ITrainerCurrentMonthAnalyticsService
    {
        CurrentMonthTrainerAnalyticsDto GetCurrentMonthsAnalyticMetrics(List<TrainerDailyRevenue> currentRevenueRecords);
    }
}
