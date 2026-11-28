using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Records;

namespace ClientDashboard_API.Interfaces.Repositories
{
    public interface IPaymentRepository
    {
        Task<Payment?> GetPaymentByIdAsync(int id);

        Task<Payment?> GetPaymentWithClientByIdAsync(int id);

        Task<Payment?> GetPaymentWithRelatedEntitiesById(int id);

        Task<List<PaymentResponseDto>> GetTrainerPaymentDtosAsync(int trainerId);

        Task<List<PaymentResponseDto>> GetClientPaymentDtosAsync(int clientId);

        Task<PaymentTotals> GetTrainerPaymentTotalsForMonthAsync(int trainerId, int month, int year);


        Task<List<Payment>> GetAllInvisiblePaymentsAsync();

        Task<List<Payment>> GetAllTrainerPaymentsIncludingInvisibleStatusAsync(Trainer trainer);

        void UpdatePaymentDetails(Payment payment, PaymentUpdateRequestDto newPaymentInfo);

        Task UpdateAllTrainerPaymentsToVisibleStatusAsync(Trainer trainer);

        Task<decimal> CalculateClientTotalLifetimeValueAsync(Client client, DateOnly tillDate);

        Task AddNewPaymentAsync(Trainer trainer, Client client, int numberOfSessions, decimal blockPrice, DateOnly paymentDate, bool? confirmed);

        Task<int> FilterOldClientPaymentsAsync(List<Client> deletedClients);

        void DisablePaymentVisibility(Payment payment);

        void DeletePayment(Payment payment);

        void DeletePayments(List<Payment> payments);

    }
}
