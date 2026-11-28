namespace ClientDashboard_API.DTOs
{
    public class WorkoutResponseDto
    {
        public required int Id { get; set; }

        public required string ClientName { get; set; }

        public required string WorkoutTitle { get; set; }

        public required DateOnly SessionDate { get; set; }

        public int CurrentBlockSession { get; set; }

        public int? TotalBlockSessions { get; set; }

        public required int Duration { get; set; }

        public DateTime? StartDateTime { get; set; }

        public DateTime? EndDateTime { get; set; }
    }
}
