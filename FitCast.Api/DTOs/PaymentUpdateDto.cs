namespace FitCast.Api.DTOs
{
    public class PaymentUpdateDto
    {
        public required decimal Amount { get; set; }

        public required string Currency { get; set; }

        public required int NumberOfSessions { get; set; }

        public required DateOnly PaymentDate { get; set; }

        public required bool Confirmed { get; set; }
    }
}
