using FitCast.Api.DTOs;
using FitCast.Api.Entities.ML.NET_Training_Entities;
using FitCast.Api.Interfaces.Repositories;

namespace FitCast.Api.Data
{
    public class ClientDailyFeatureRepository(DataContext context) : IClientDailyFeatureRepository
    {
        public async Task AddNewRecordAsync(ClientDailyDataAddDto clientData)
        {
            var clientDailyFeature = new ClientDailyFeature
            {
                AsOfDate = clientData.AsOfDate,
                SessionsIn7d = clientData.SessionsIn7d,
                SessionsIn28d = clientData.SessionsIn28d,
                DaysSinceLastSession = clientData.DaysSinceLastSession,
                RemainingSessions = clientData.RemainingSessions,
                AverageSessionDuration = clientData.AverageSessionDuration,
                LifeTimeValue = clientData.LifeTimeValue,
                CurrentlyActive = clientData.CurrentlyActive,
                ClientId = clientData.ClientId,
            };

            await context.ClientDailyFeature.AddAsync(clientDailyFeature);
        }
    }
}
