using FitCast.Api.Records;

namespace FitCast.Api.DTOs
{
    public class CurrentMonthTrainerAnalyticsDto
    {
        public int BaseClients { get; set; }

        public int MonthlyClientSessions { get; set; }

        public decimal TotalRevenue { get; set; }

        public decimal CollectedRevenue { get; set; }

        public decimal OutstandingRevenue { get; set; }

        public int TotalWorktimeMinutes { get; set; }

        public decimal RevenuePerWorkingDay { get; set; }

        public List<WeeklySessionsCount> WeeklySessionsCounts { get; set; } = [];

        public MonthComparisonDto? Comparison { get; set; } 
    }
}
