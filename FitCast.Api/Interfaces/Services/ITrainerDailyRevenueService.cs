using FitCast.Api.Entities;
using System.Reflection.Metadata.Ecma335;

namespace FitCast.Api.Interfaces.Services
{
    public interface ITrainerDailyRevenueService
    {
        Task ExecuteTrainerDailyRevenueGatheringAsync(Trainer trainer);

        Task<decimal> CalculateTotalClientGeneratedRevenueAtDateAsync(Trainer trainer, DateOnly dateForSessions);

        Task<decimal> CalculateTotalClientGeneratedRevenueBetweenDatesAsync(Trainer trainer, DateOnly startDate, DateOnly endDate);

        int CalculateClientMonthlyDifference(Trainer trainer, DateOnly currentDate);

        Task<int> ReturnMonthlyClientSessionsThusFarAsync(Trainer trainer, DateOnly startDate, DateOnly endDate);

        DateOnly GatherFirstDayOfCurrentMonth(DateOnly currentDate);
    }
}
