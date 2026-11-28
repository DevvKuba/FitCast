using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;

namespace ClientDashboard_API.Interfaces.Repositories
{
    public interface IWorkoutRepository
    {
        Task<List<WorkoutResponseDto>> GetTrainerWorkoutDtosAsync(int trainerId);

        Task<List<WorkoutResponseDto>> GetClientWorkoutDtosAsync(int clientId);

        Task<List<Workout>> GetAllWorkoutsAssociatedWithTrainerIgnoringQueryFiltersAsync(Trainer trainer);

        Task<List<Workout>> GetTrainerWorkoutsBetweenDatesIgnoringQueryFiltersAsync(int trainerId, DateOnly fromDate, DateOnly toDate);

        Task<Workout?> GetWorkoutByIdAsync(int id);

        Task<Workout?> GetWorkoutByIdWithClientAsync(int id);

        Task<Workout?> GetClientWorkoutAtDateByNameAsync(string clientName, DateOnly workoutDate);

        Task<Workout?> GetClientWorkoutAtDateByIdAsync(int id, DateOnly workoutDate);

        Task<int> GetClientWorkoutCountForTrainerAtDateAsync(Trainer trainer, DateOnly workoutDate);

        Task<int> GetTotalClientSessionDurationAtDateAsync(Trainer trainer, DateOnly sessionsDate);

        Task<int> GetSessionCountLast7DaysAsync(Client client, DateOnly untilDate);

        Task<int> GetSessionCountLast28DaysAsync(Client client, DateOnly untilDate);

        Task<int?> GetDaysFromLastSessionAsync(Client client, DateOnly untilDate);

        Task<int> CalculateClientMeanWorkoutDurationAsync(Client client, DateOnly tillDate);

        Task<double?> GetTrainerAverageWorkoutDurationSinceAsync(int trainerId, DateOnly fromDate);

        void UpdateWorkout(Workout existingWorkout, string workoutTitle, DateOnly sessionDate, int duration, DateTime startUtc);

        Task AddWorkoutAsync(Client client, string workoutTitle, DateOnly workoutDate, int? duration);

        Task AddSyncedWorkoutAsync(Client client, BookedSessionSlot sessionSlot, DateOnly sessionDate);

        void RemoveWorkout(Workout workout);

    }
}
