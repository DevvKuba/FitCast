using ClientDashboard_API.Data.Migrations;
using System.ComponentModel.DataAnnotations;

namespace ClientDashboard_API.Entities
{
    public class Client : UserBase
    {
        public int? TrainerId { get; set; }
        public bool IsActive { get; set; } = true;

        public int CurrentBlockSession { get; set; }

        public int? TotalBlockSessions { get; set; }

        public const int NotesMaxLength = 2000;

        [MaxLength(NotesMaxLength)]
        public string? Notes { get; set; }

        public List<Workout> Workouts { get; set; } = [];

        // navigration properties
        public Trainer? Trainer { get; set; } = null;
    }
}
