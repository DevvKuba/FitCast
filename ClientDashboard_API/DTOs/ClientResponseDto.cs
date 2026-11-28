namespace ClientDashboard_API.DTOs
{
    public class ClientResponseDto
    {
        public required int Id { get; set; }

        public required string FirstName { get; set; }

        public string? Surname { get; set; }

        public required bool IsActive { get; set; }

        public required int CurrentBlockSession { get; set; }

        public int? TotalBlockSessions { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? Notes { get; set; }
    }
}
