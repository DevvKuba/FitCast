using FitCast.Api.Data;
using FitCast.Api.Entities;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Services;

namespace FitCast.Api.Helpers
{
    public class TrainerDependencyRemovalHelper(IUnitOfWork unitOfWork) : ITrainerDependencyRemovalHelper
    {
        public async Task RemoveAllTrainerAssociatedDependenciesAsync(Trainer trainer)
        {
            var trainerClients = await unitOfWork.ClientRepository.GetAllTrainerClientsIncludingSoftDeleteAsync(trainer.Id);
            
            var trainerNotifications = await unitOfWork.NotificationRepository.ReturnAllTrainerNotificationsAsync(trainer);

            var trainerPayments = await unitOfWork.PaymentRepository.GetAllTrainerPaymentsIncludingInvisibleStatusAsync(trainer);

            await unitOfWork.BookingSeriesRepository.RemoveAllBookingSeriesForTrainerAsync(trainer);

            await unitOfWork.BookedSessionSlotRepository.RemoveAllBookedSessionSlotsForTrainerAsync(trainer);

            unitOfWork.ClientRepository.RemoveClients(trainerClients);
            unitOfWork.NotificationRepository.DeleteNotifications(trainerNotifications);
            unitOfWork.PaymentRepository.DeletePayments(trainerPayments);
        }
    }
}
