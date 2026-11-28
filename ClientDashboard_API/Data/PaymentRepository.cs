using AutoMapper;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Records;
using ClientDashboard_API.Interfaces.Repositories;
using FluentEmail.Core;
using Microsoft.EntityFrameworkCore;
using Twilio.Rest.Trunking.V1;

namespace ClientDashboard_API.Data
{
    public class PaymentRepository(DataContext context, IMapper mapper) : IPaymentRepository
    {
        public async Task<List<PaymentResponseDto>> GetTrainerPaymentDtosAsync(int trainerId)
        {
            return await BuildPaymentDtoQuery(context.Payments.Where(p => p.TrainerId == trainerId && p.IsVisible)).ToListAsync();
        }

        public async Task<List<PaymentResponseDto>> GetClientPaymentDtosAsync(int clientId)
        {
            return await BuildPaymentDtoQuery(context.Payments.Where(p => p.ClientId == clientId)).ToListAsync();
        }

        public async Task<PaymentTotals> GetTrainerPaymentTotalsForMonthAsync(int trainerId, int month, int year)
        {
            var monthPayments = await context.Payments
                .Where(p => p.TrainerId == trainerId && p.PaymentDate.Month == month && p.PaymentDate.Year == year)
                .Select(p => new { p.Amount, p.Confirmed })
                .ToListAsync();

            var collected = monthPayments.Where(p => p.Confirmed).Sum(p => p.Amount);
            var outstanding = monthPayments.Where(p => !p.Confirmed).Sum(p => p.Amount);

            return new PaymentTotals(collected, outstanding);
        }

        public async Task<List<Payment>> GetAllInvisiblePaymentsAsync()
        {
            return await context.Payments
                .Where(p => p.IsVisible == false)
                .IgnoreQueryFilters()
                .ToListAsync();
        }

        public async Task<List<Payment>> GetAllTrainerPaymentsIncludingInvisibleStatusAsync(Trainer trainer)
        {
            var payments = await context.Payments
                .Where(p => p.TrainerId == trainer.Id)
                .IgnoreQueryFilters()
                .ToListAsync();
            return payments;
        }

        public async Task<Payment?> GetPaymentByIdAsync(int id)
        {
            var payment = await context.Payments.Where(p => p.Id == id).FirstOrDefaultAsync();
            return payment;
        }

        public async Task<Payment?> GetPaymentWithClientByIdAsync(int id)
        {
            var payment = await context.Payments
                .Where(p => p.Id == id)
                .Include(p => p.Client)
                .FirstOrDefaultAsync();
            return payment;
        }


        public async Task<Payment?> GetPaymentWithRelatedEntitiesById(int id)
        {
            var payment = await context.Payments.Where(p => p.Id == id)
                .Include(p => p.Trainer)
                .Include(p => p.Client)
                .FirstOrDefaultAsync();

            return payment;
        }

        public void UpdatePaymentDetails(Payment payment, PaymentUpdateRequestDto newPaymentInfo)
        {
            PaymentUpdateDto paymentUpdateInfo = new PaymentUpdateDto
            {
                Amount = newPaymentInfo.Amount,
                Currency = newPaymentInfo.Currency,
                NumberOfSessions = newPaymentInfo.NumberOfSessions,
                PaymentDate = DateOnly.Parse(newPaymentInfo.PaymentDate),
                Confirmed = newPaymentInfo.Confirmed,
            };
            mapper.Map(paymentUpdateInfo, payment);
        }

        public async Task UpdateAllTrainerPaymentsToVisibleStatusAsync(Trainer trainer)
        {
            await context.Payments
                .Where(p => p.TrainerId == trainer.Id)
                .IgnoreQueryFilters()
                .ForEachAsync(p => p.IsVisible = true);

        }

        public async Task<decimal> CalculateClientTotalLifetimeValueAsync(Client client, DateOnly tillDate)
        {
            var confirmedClientPayments = await context.Payments
                .Where(p => p.ClientId == client.Id && p.Confirmed == true).ToListAsync();

            decimal totalValue = confirmedClientPayments.Select(p => p.Amount).Sum();
            return totalValue;
        }


        public async Task AddNewPaymentAsync(Trainer trainer, Client client, int numberOfSessions, decimal blockPrice, DateOnly paymentDate, bool? confirmed)
        {
            var payment = new Payment
            {
                TrainerId = trainer.Id,
                ClientId = client.Id,
                Currency = trainer.DefaultCurrency ?? "£",
                Amount = blockPrice,
                NumberOfSessions = numberOfSessions,
                PaymentDate = paymentDate,
                Confirmed = confirmed ?? false
            };
            await context.Payments.AddAsync(payment);
        }

        public async Task<int> FilterOldClientPaymentsAsync(List<Client> deletedClients)
        {
            // any payment associated with deleted clients clientId -> are to be collected

            var deletedClientIds = deletedClients.Select(c => c.Id).ToList();

            var oldPayments = await context.Payments.Where(p => deletedClientIds.Contains(p.ClientId ?? 0)).ToListAsync();

            foreach(Payment p in oldPayments)
            {
                p.IsVisible = false;
            }
            return oldPayments.Count;

        }

        public void DisablePaymentVisibility(Payment payment)
        {
            payment.IsVisible = false;
        }

        public void DeletePayment(Payment payment)
        {
            context.Remove(payment);
        }

        public void DeletePayments(List<Payment> payments)
        {
            foreach (var p in payments)
            {
                context.Payments.Remove(p);
            }
        }

        // Pending payments first, then newest. A deleted client's payments keep showing under a placeholder name.
        private static IQueryable<PaymentResponseDto> BuildPaymentDtoQuery(IQueryable<Payment> payments)
        {
            return payments
                .OrderBy(p => p.Confirmed)
                .ThenByDescending(p => p.PaymentDate)
                .Select(p => new PaymentResponseDto
                {
                    Id = p.Id,
                    ClientId = p.ClientId,
                    ClientName = p.Client != null ? p.Client.FirstName : RemovedClientName,
                    Amount = p.Amount,
                    Currency = p.Currency,
                    NumberOfSessions = p.NumberOfSessions,
                    PaymentDate = p.PaymentDate,
                    Confirmed = p.Confirmed
                });
        }

        private const string RemovedClientName = "Removed Client";
    }
}
