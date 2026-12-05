using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface IBookingMaterializationService
    {
        Task MaterializeBookingSeriesAsync(BookingSeries series);
    }
}
