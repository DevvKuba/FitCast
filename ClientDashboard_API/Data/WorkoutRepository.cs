using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ClientDashboard_API.Data
{
    public class WorkoutRepository(DataContext context) : IWorkoutRepository
    {
        public async Task<List<WorkoutResponseDto>> GetTrainerWorkoutDtosAsync(int trainerId)
        {
            return await BuildWorkoutDtoQuery(context.Workouts.Where(w => w.Client!.TrainerId == trainerId)).ToListAsync();
        }

        public async Task<List<WorkoutResponseDto>> GetClientWorkoutDtosAsync(int clientId)
        {
            return await BuildWorkoutDtoQuery(context.Workouts.Where(w => w.ClientId == clientId)).ToListAsync();
        }

        public async Task<Workout?> GetWorkoutByIdAsync(int id)
        {
            Workout? workout = await context.Workouts.Where(x => x.Id == id).FirstOrDefaultAsync();
            return workout;
        }

        public async Task<Workout?> GetWorkoutByIdWithClientAsync(int id)
        {
            Workout? workout = await context.Workouts
                .Where(x => x.Id == id)
                .Include(x => x.Client)
                .FirstOrDefaultAsync();
            return workout;
        }

        public async Task<List<Workout>> GetAllWorkoutsAssociatedWithTrainerIgnoringQueryFiltersAsync(Trainer trainer)
        {
            var allAssociatedClients = await context.Client
                .IgnoreQueryFilters()
                .Include(c => c.Workouts)
                .Where(c => c.TrainerId == trainer.Id)
                .ToListAsync();

            return allAssociatedClients.SelectMany(c => c.Workouts).ToList();
        }

        // Includes workouts of deleted clients, matching what the nightly revenue snapshot counts
        public async Task<List<Workout>> GetTrainerWorkoutsBetweenDatesIgnoringQueryFiltersAsync(int trainerId, DateOnly fromDate, DateOnly toDate)
        {
            return await context.Workouts
                .IgnoreQueryFilters()
                .Where(w => w.Client!.TrainerId == trainerId && w.SessionDate >= fromDate && w.SessionDate <= toDate)
                .ToListAsync();
        }

        public async Task<int> GetClientWorkoutCountForTrainerAtDateAsync(Trainer trainer, DateOnly workoutDate)
        {
            var totalWorkouts = await context.Workouts.
                Where(x => x.SessionDate == workoutDate &&
                x.Client!.TrainerId == trainer.Id)
                .IgnoreQueryFilters()
                .ToListAsync();

            return totalWorkouts.Count;
        }

        public async Task<int> GetTotalClientSessionDurationAtDateAsync(Trainer trainer, DateOnly sessionsDate)
        {
            var trainerClients = trainer.Clients;

            var workoutsAtDate = await context.Workouts
                 .Where(w => w.SessionDate == sessionsDate &&
                 w.Client!.TrainerId == trainer.Id)
                 .IgnoreQueryFilters()
                 .ToListAsync();

            return workoutsAtDate.Sum(w => w.Duration);
        }

        public async Task<Workout?> GetClientWorkoutAtDateByNameAsync(string clientName, DateOnly workoutDate)
        {
            Workout? clientData = await context.Workouts.Where(x => x.SessionDate == workoutDate && x.ClientName == clientName.ToLower()).FirstOrDefaultAsync();
            return clientData;
        }

        public async Task<Workout?> GetClientWorkoutAtDateByIdAsync(int clientId, DateOnly workoutDate)
        {
            Workout? clientData = await context.Workouts.Where(x => x.SessionDate == workoutDate && x.ClientId == clientId).FirstOrDefaultAsync();
            return clientData;
        }

        public async Task<int> GetSessionCountLast7DaysAsync(Client client, DateOnly untilDate)
        {
            var dateFrom7DaysAgo = untilDate.AddDays(-7);

            var workoutsTillDate = await context.Workouts.Where(w => w.SessionDate >= dateFrom7DaysAgo && w.SessionDate <= untilDate && w.ClientId == client.Id).ToListAsync();
            return workoutsTillDate.Count;
        }

        public async Task<int> GetSessionCountLast28DaysAsync(Client client, DateOnly untilDate)
        {
            var dateFrom7DaysAgo = untilDate.AddDays(-28);

            var workoutsTillDate = await context.Workouts.Where(w => w.SessionDate >= dateFrom7DaysAgo && w.SessionDate <= untilDate && w.ClientId == client.Id).ToListAsync();
            return workoutsTillDate.Count;
        }

        public async Task<int?> GetDaysFromLastSessionAsync(Client client, DateOnly untilDate)
        {
            var lastSession = await context.Workouts
                .Where(w => w.ClientId == client.Id)
                .OrderByDescending(w => w.SessionDate)
                .FirstOrDefaultAsync();

            int? daysFromLastSession = lastSession == null ? null : untilDate.DayNumber - lastSession.SessionDate.DayNumber;
            return daysFromLastSession;

        }

        public void UpdateWorkout(Workout existingWorkout, string workoutTitle, DateOnly sessionDate, int duration, DateTime startUtc)
        {
            existingWorkout.WorkoutTitle = workoutTitle;
            existingWorkout.SessionDate = sessionDate;
            existingWorkout.Duration = duration;
            existingWorkout.StartDateTime = startUtc;
            existingWorkout.EndDateTime = startUtc.AddMinutes(duration);
        }

        public async Task<double?> GetTrainerAverageWorkoutDurationSinceAsync(int trainerId, DateOnly fromDate)
        {
            var durations = await context.Workouts
                .Where(w => w.Client!.TrainerId == trainerId && w.SessionDate >= fromDate && w.Duration > 0)
                .Select(w => w.Duration)
                .ToListAsync();

            return durations.Count == 0 ? null : durations.Average();
        }

        public async Task<int> CalculateClientMeanWorkoutDurationAsync(Client client, DateOnly tillDate)
        {
           var workoutsTillDate = await context.Workouts.Where(w => w.SessionDate <= tillDate && w.ClientId == client.Id).ToListAsync();

            int meanDuration = workoutsTillDate.Count == 0 ? 0 : (int)Math.Round(workoutsTillDate.Select(w => w.Duration).Average());
            return meanDuration;
        }


        public async Task AddWorkoutAsync(Client client, string workoutTitle, DateOnly workoutDate, int? duration)
        {
            await context.Workouts.AddAsync(new Workout
            {
                ClientId = client.Id,
                ClientName = client.FirstName,
                WorkoutTitle = workoutTitle,
                SessionDate = workoutDate,
                CurrentBlockSession = client.CurrentBlockSession,
                TotalBlockSessions = client.TotalBlockSessions,
                Duration = duration ?? 0,
            });
        }

        public async Task AddSyncedWorkoutAsync(Client client, BookedSessionSlot sessionSlot, DateOnly sessionDate)
        {
            await context.Workouts.AddAsync(new Workout
            {
                ClientId = client.Id,
                ClientName = client.FirstName,
                WorkoutTitle = sessionSlot.Title,
                SessionDate = sessionDate,
                CurrentBlockSession = client.CurrentBlockSession,
                TotalBlockSessions = client.TotalBlockSessions,
                Duration = (int)(sessionSlot.EndDateTime - sessionSlot.StartDateTime).TotalMinutes,
                StartDateTime = sessionSlot.StartDateTime,
                EndDateTime = sessionSlot.EndDateTime,
                BookedSessionSlot = sessionSlot
            });
        }

        public void RemoveWorkout(Workout workout)
        {
            context.Workouts.Remove(workout);
        }

        // Newest first, by date and then start time
        private static IQueryable<WorkoutResponseDto> BuildWorkoutDtoQuery(IQueryable<Workout> workouts)
        {
            return workouts
                .OrderByDescending(w => w.SessionDate)
                .ThenByDescending(w => w.StartDateTime)
                .Select(w => new WorkoutResponseDto
                {
                    Id = w.Id,
                    ClientName = w.ClientName,
                    WorkoutTitle = w.WorkoutTitle,
                    SessionDate = w.SessionDate,
                    CurrentBlockSession = w.CurrentBlockSession,
                    TotalBlockSessions = w.TotalBlockSessions,
                    Duration = w.Duration,
                    StartDateTime = w.StartDateTime,
                    EndDateTime = w.EndDateTime
                });
        }
    }
}
