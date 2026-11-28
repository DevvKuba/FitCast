namespace ClientDashboard_API.DTOs
{
    public class PaymentResponseDto
    {
        public required int Id { get; set; }

        public int? ClientId { get; set; }

        public required string ClientName { get; set; }

        public required decimal Amount { get; set; }

        public required string Currency { get; set; }

        public required int NumberOfSessions { get; set; }

        public required DateOnly PaymentDate { get; set; }

        public required bool Confirmed { get; set; }
    }
}
