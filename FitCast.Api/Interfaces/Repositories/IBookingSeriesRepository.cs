using FitCast.Api.DTOs;
using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Repositories
{
    public interface IBookingSeriesRepository
    {
        Task<List<BookingSeries>> GetAllBookingSeriesAsync();

        Task<BookingSeries?> GetTrainerBookingSeriesByIdAsync(int trainerId, int bookingSeriesId);

        Task<List<BookingSeriesDto>> GetTrainerBookingSeriesDtosAsync(int trainerId);

        Task<BookingSeriesDto?> GetTrainerBookingSeriesDtoByIdAsync(int trainerId, int bookingSeriesId);

        Task<BookingSeries?> GetBookingSeriesByIdWithTrainer(int trainerId, int bookingSeriesId);

        void UpdateBookingSeriesAndResetMaterializedUntil(BookingSeries bookingSeries, BookingSeriesUpdateDto updatedBookingSeries);

        void DeleteBookingSeries(BookingSeries bookingSeries);

        Task<BookingSeries> CreateBookingSeriesUnderTrainerAsync(Trainer trainer, BookingSeriesCreateDto bookingSeriesDetails);

        Task RemoveAllBookingSeriesForTrainerAsync(Trainer trainer);

        Task RemoveAllBookingSeriesForClientAsync(Client client);
    }
}
