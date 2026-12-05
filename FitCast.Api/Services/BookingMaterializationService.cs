using FitCast.Api.DTOs;
using FitCast.Api.Entities;
using FitCast.Api.Enums;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Services;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FitCast.Api.Services
{
    public class BookingMaterializationService(IUnitOfWork unitOfWork, TimeProvider timeProvider) : IBookingMaterializationService
    {
        public async Task MaterializeBookingSeriesAsync(BookingSeries series)
        {
            if(!Enum.IsDefined(series.Recurrence))
            {
                throw new InvalidOperationException("Reocurrance not set to valid value");
            }

            var offset = series.MaterializedUntil.DayNumber - series.StartDate.DayNumber;
            var interval = (int)series.Recurrence;

            if (offset < -interval || offset % interval != 0) // checking its the same weekday & at most one step behind materialization
            {
                throw new InvalidOperationException($"Booking series {series.Id} watermark is misaligned");
            }

            var tz = TimeZoneInfo.FindSystemTimeZoneById(series.Trainer.TimeZoneId);

            var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

            var nowLocal = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, tz);

            var todayLocal = DateOnly.FromDateTime(nowLocal);

            var targetDate = todayLocal.AddDays(90);

            var next = series.MaterializedUntil.AddDays(interval);

            while(next <= targetDate)
            {
                var localStart = next.ToDateTime(series.StartTime);
                var startUtc = TimeZoneInfo.ConvertTimeToUtc(localStart, tz);

                if(startUtc < nowUtc)
                {
                    series.MaterializedUntil = next;
                    next = next.AddDays(interval);
                    continue;
                }

                var endUtc = startUtc.AddMinutes(series.Duration);

                var newBookedSessionSlot = new MaterializedBookedSessionSlotDto
                {
                    TrainerId = series.TrainerId,
                    BookingSeries = series,
                    ClientId = series.ClientId,
                    Title = series.Title,
                    Description = series.Description,
                    StartDateTime = startUtc,
                    EndDateTime = endUtc
                };

                await unitOfWork.BookedSessionSlotRepository.AddBookedMaterializedSlotsAsync(newBookedSessionSlot);

                series.MaterializedUntil = next;
                next = next.AddDays(interval);
            }
        }
    }
}
