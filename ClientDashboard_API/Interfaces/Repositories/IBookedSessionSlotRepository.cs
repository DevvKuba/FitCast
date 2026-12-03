using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;

namespace ClientDashboard_API.Interfaces.Repositories
{
    public interface IBookedSessionSlotRepository
    {
        Task<BookedSessionSlot?> GetTrainerBookedSessionSlotByIdAsync(int trainerId, int sessionId);
        Task<List<BookedSessionSlot>> GetTrainerFinishedScheduledSlotsAsync(int trainerId, DateTime nowUtc);
        Task<List<BookedSessionSlotViewDto>> GetClientActiveSlotsInRangeAsync(int trainerId, int clientId, DateTime rangeStartUtc, DateTime rangeEndUtc);
        Task<List<BookedSessionSlotViewDto>> GetTrainerBookedSessionSlotsInRangeAsync(int trainerId, DateTime rangeStartUtc, DateTime rangeEndUtc);
        void UpdateBookedSessionSlot(BookedSessionSlot bookedSessionSlot, BookedSessionSlotDto updatedBookedSessionSlot);
        void UpdateSyncedSlotFromWorkout(BookedSessionSlot syncedSlot, string title, DateTime startUtc, DateTime endUtc);

        Task AddBookingSlotForTrainerAsync(Trainer trainer, BookedSessionSlotDto bookedSessionSlotDto);

        Task<BookedSessionSlot> AddSyncedSlotAsync(int trainerId, int clientId, string title, DateTime startUtc, DateTime endUtc);

        Task AddBookedMaterializedSlotsAsync(MaterializedBookedSessionSlotDto sessionSlotDto);

        Task UpdateFutureScheduledSlotsToTimeZoneAsync(int trainerId, TimeZoneInfo oldZone, TimeZoneInfo newZone, DateTime fromUtc);

        Task RemoveBookedSessionSlotsAtCutOffDateAsync(int seriesId, DateTime dateCutOff);
        Task RemoveAllBookedSessionSlotsForTrainerAsync(Trainer trainer);

        void RemoveBookedSessionSlot(BookedSessionSlot sessionSlot);
    }
}
