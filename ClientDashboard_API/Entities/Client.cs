using System.ComponentModel.DataAnnotations;

namespace ClientDashboard_API.Entities
{
    public class Client
    {
        public const int NotesMaxLength = 2000;

        public int Id { get; set; }

        public int? TrainerId { get; set; }

        public required string FirstName { get; set; }

        public string? Surname { get; set; }

        public bool IsActive { get; set; } = true;

        public int CurrentBlockSession { get; set; }

        public int? TotalBlockSessions { get; set; }

        [MaxLength(NotesMaxLength)]
        public string? Notes { get; set; }

        public bool IsDeleted { get; set; } = false;

        public DateTime? DeletedAt { get; set; }

        public DateTime CreatedAt { get; private set; }

        public List<Workout> Workouts { get; set; } = [];

        // navigration properties
        public Trainer? Trainer { get; set; } = null;
    }
}
