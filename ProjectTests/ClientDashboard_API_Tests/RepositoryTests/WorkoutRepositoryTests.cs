using AutoMapper;
using ClientDashboard_API.Data;
using ClientDashboard_API.Dto_s;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Enums;
using ClientDashboard_API.Helpers;
using ClientDashboard_API.Interfaces.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ClientDashboard_API_Tests.RepositoryTests
{
    public class WorkoutRepositoryTests
    {
        private readonly DataContext _context;
        private readonly WorkoutRepository _workoutRepository;
        private readonly UnitOfWork _unitOfWork;

        public WorkoutRepositoryTests()
        {
            var testUnitOfWork = new TestUnitOfWork();
            _context = testUnitOfWork.context;
            _workoutRepository = testUnitOfWork.workoutRepository;
            _unitOfWork = testUnitOfWork.unitOfWork;

        }

        [Fact]
        public async Task TestAddingWorkoutAsync()
        {
            var client = new Client { Role = UserRole.Client, FirstName = "Rob", CurrentBlockSession = 1, TotalBlockSessions = 4, Workouts = [] };
            var workoutTitle = "test session";
            var workoutDate = DateOnly.Parse("19/06/2025");
            var duration = 60; // 60 minutes

            await _workoutRepository.AddWorkoutAsync(client, workoutTitle, workoutDate, duration);
            await _unitOfWork.Complete();

            var databaseWorkout = await _context.Workouts.FirstOrDefaultAsync();

            Assert.True(_context.Workouts.Any(x => x.Equals(databaseWorkout)));
            Assert.Equal(databaseWorkout!.WorkoutTitle, workoutTitle);
            Assert.Equal(databaseWorkout!.SessionDate, workoutDate);
            Assert.Equal(databaseWorkout!.Duration, duration);
        }

        [Fact]
        public async Task TestRemovingWorkoutAsync()
        {
            var client = new Client { Role = UserRole.Client, FirstName = "Rob", CurrentBlockSession = 1, TotalBlockSessions = 4, Workouts = [] };
            var workoutTitle = "test session";
            var workoutDate = DateOnly.Parse("19/06/2025");
            var duration = 60; // 60 minutes

            await _workoutRepository.AddWorkoutAsync(client, workoutTitle, workoutDate, duration);
            await _unitOfWork.Complete();

            var databaseWorkout = await _context.Workouts.FirstOrDefaultAsync();
            _workoutRepository.RemoveWorkout(databaseWorkout!);
            await _unitOfWork.Complete();

            Assert.False(_context.Workouts.Any());
        }

        [Fact]
        public async Task TestGettingExistingtClientWorkoutAtDateAsync()
        {
            var testWorkout = new Workout
            {
                ClientName = "rob",
                WorkoutTitle = "workout 1",
                SessionDate = DateOnly.Parse("19/06/2024")
            };
            await _context.Workouts.AddAsync(testWorkout);

            await _unitOfWork.Complete();

            var workout = await _workoutRepository.GetClientWorkoutAtDateByNameAsync("rob", DateOnly.Parse("19/06/2024"));

            Assert.Equal(workout, testWorkout);
        }

        [Fact]
        public async Task TestGettingNonExistingtClientWorkoutAtDateAsync()
        {
            var testWorkout = new Workout
            {
                ClientName = "rob",
                WorkoutTitle = "workout 1",
                SessionDate = DateOnly.Parse("19/06/2025")
            };
            await _context.Workouts.AddAsync(testWorkout);

            await _unitOfWork.Complete();

            var workout = await _workoutRepository.GetClientWorkoutAtDateByNameAsync("rob", DateOnly.Parse("19/06/2024"));

            Assert.NotEqual(workout, testWorkout);
        }

        [Fact]
        public async Task TestGetSpecificClientsWorkoutsAsync()
        {
            var client1 = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            var client2 = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "mark", 
                CurrentBlockSession = 2, 
                TotalBlockSessions = 8, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client1);
            await _context.Client.AddAsync(client2);
            await _unitOfWork.Complete();

            await _context.Workouts.AddAsync(new Workout
            {
                ClientId = client1.Id,
                ClientName = "rob",
                WorkoutTitle = "workout 1",
                SessionDate = DateOnly.Parse("19/06/2024"),
                Client = client1
            });
            await _context.Workouts.AddAsync(new Workout
            {
                ClientId = client2.Id,
                ClientName = "mark",
                WorkoutTitle = "workout 2",
                SessionDate = DateOnly.Parse("20/06/2024"),
                Client = client2
            });
            await _unitOfWork.Complete();

            var trainer = new Trainer { FirstName = "john", Surname = "doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();
            client1.TrainerId = trainer.Id;
            client2.TrainerId = trainer.Id;
            await _unitOfWork.Complete();

            var workouts = await _workoutRepository.GetTrainerWorkoutDtosAsync(trainer.Id);

            Assert.Equal(2, workouts.Count);
            Assert.Contains(workouts, w => w.WorkoutTitle == "workout 1");
            Assert.Contains(workouts, w => w.WorkoutTitle == "workout 2");
            Assert.Equal("workout 2", workouts[0].WorkoutTitle);
        }

        [Fact]
        public async Task TestGetWorkoutByIdAsync()
        {
            var workout = new Workout
            {
                ClientName = "rob",
                WorkoutTitle = "test workout",
                SessionDate = DateOnly.Parse("19/06/2024")
            };
            await _context.Workouts.AddAsync(workout);
            await _unitOfWork.Complete();

            var retrievedWorkout = await _workoutRepository.GetWorkoutByIdAsync(workout.Id);

            Assert.NotNull(retrievedWorkout);
            Assert.Equal(workout.Id, retrievedWorkout.Id);
            Assert.Equal("test workout", retrievedWorkout.WorkoutTitle);
        }

        [Fact]
        public async Task TestGetWorkoutByIdReturnsNullForNonExistentIdAsync()
        {
            var workout = await _workoutRepository.GetWorkoutByIdAsync(999);

            Assert.Null(workout);
        }

        [Fact]
        public async Task TestGetWorkoutByIdWithClientAsync()
        {
            var client = new Client { Role = UserRole.Client, FirstName = "rob", CurrentBlockSession = 1, TotalBlockSessions = 4, Workouts = [] };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var workout = new Workout
            {
                ClientId = client.Id,
                ClientName = "rob",
                WorkoutTitle = "test workout",
                SessionDate = DateOnly.Parse("19/06/2024")
            };
            await _context.Workouts.AddAsync(workout);
            await _unitOfWork.Complete();

            var retrievedWorkout = await _workoutRepository.GetWorkoutByIdWithClientAsync(workout.Id);

            Assert.NotNull(retrievedWorkout);
            Assert.Equal(workout.Id, retrievedWorkout.Id);
            Assert.NotNull(retrievedWorkout.Client);
            Assert.Equal(client.Id, retrievedWorkout.Client.Id);
        }

        [Fact]
        public async Task TestGetWorkoutByIdWithClientReturnsNullForNonExistentIdAsync()
        {
            var workout = await _workoutRepository.GetWorkoutByIdWithClientAsync(999);

            Assert.Null(workout);
        }

        [Fact]
        public async Task TestGetClientWorkoutsAsync()
        {
            var client = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            await _context.Workouts.AddAsync(new Workout
            {
                ClientId = client.Id,
                ClientName = "rob",
                WorkoutTitle = "workout 1",
                SessionDate = DateOnly.Parse("19/06/2024"),
                Client = client
            });
            await _context.Workouts.AddAsync(new Workout
            {
                ClientId = client.Id,
                ClientName = "rob",
                WorkoutTitle = "workout 2",
                SessionDate = DateOnly.Parse("20/06/2024"),
                Client = client
            });
            await _unitOfWork.Complete();

            var workouts = await _workoutRepository.GetClientWorkoutDtosAsync(client.Id);

            Assert.Equal(2, workouts.Count);
            Assert.Equal("workout 2", workouts[0].WorkoutTitle);
            Assert.Equal("workout 1", workouts[1].WorkoutTitle);
        }

        [Fact]
        public async Task TestGetClientWorkoutAtDateByIdAsync()
        {
            var client = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var testWorkout = new Workout
            {
                ClientId = client.Id,
                ClientName = "rob",
                WorkoutTitle = "workout 1",
                SessionDate = DateOnly.Parse("19/06/2024")
            };
            await _context.Workouts.AddAsync(testWorkout);
            await _unitOfWork.Complete();

            var workout = await _workoutRepository.GetClientWorkoutAtDateByIdAsync(client.Id, DateOnly.Parse("19/06/2024"));

            Assert.NotNull(workout);
            Assert.Equal(testWorkout.Id, workout.Id);
            Assert.Equal("workout 1", workout.WorkoutTitle);
        }

        [Fact]
        public async Task TestGetClientWorkoutAtDateByIdReturnsNullForDifferentDateAsync()
        {
            var client = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            await _context.Workouts.AddAsync(new Workout
            {
                ClientId = client.Id,
                ClientName = "rob",
                WorkoutTitle = "workout 1",
                SessionDate = DateOnly.Parse("19/06/2024")
            });
            await _unitOfWork.Complete();

            var workout = await _workoutRepository.GetClientWorkoutAtDateByIdAsync(client.Id, DateOnly.Parse("20/06/2024"));

            Assert.Null(workout);
        }

        [Fact]
        public async Task TestGetSessionCountLast7DaysAsync()
        {
            var client = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var untilDate = DateOnly.Parse("20/06/2024");
            await _context.Workouts.AddAsync(new Workout { WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("10/06/2024") });
            await _context.Workouts.AddAsync(new Workout {WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("15/06/2024") });
            await _context.Workouts.AddAsync(new Workout {WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("18/06/2024") });
            await _context.Workouts.AddAsync(new Workout {WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("20/06/2024") });
            await _unitOfWork.Complete();

            var count = await _workoutRepository.GetSessionCountLast7DaysAsync(client, untilDate);

            Assert.Equal(3, count);
        }

        [Fact]
        public async Task TestGetSessionCountLast28DaysAsync()
        {
            var client = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var untilDate = DateOnly.Parse("20/06/2024");
            await _context.Workouts.AddAsync(new Workout { WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("20/05/2024") });
            await _context.Workouts.AddAsync(new Workout {WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("25/05/2024") });
            await _context.Workouts.AddAsync(new Workout {WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("10/06/2024") });
            await _context.Workouts.AddAsync(new Workout {WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("15/06/2024") });
            await _context.Workouts.AddAsync(new Workout {WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("20/06/2024") });
            await _unitOfWork.Complete();

            var count = await _workoutRepository.GetSessionCountLast28DaysAsync(client, untilDate);

            Assert.Equal(4, count);
        }

        [Fact]
        public async Task TestGetDaysFromLastSessionAsync()
        {
            var client = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            await _context.Workouts.AddAsync(new Workout { WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("15/06/2024") });
            await _context.Workouts.AddAsync(new Workout { WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("18/06/2024") });
            await _unitOfWork.Complete();

            var untilDate = DateOnly.Parse("25/06/2024");
            var days = await _workoutRepository.GetDaysFromLastSessionAsync(client, untilDate);

            Assert.NotNull(days);
            Assert.Equal(7, days);
        }

        [Fact]
        public async Task TestGetDaysFromLastSessionReturnsNullWhenNoWorkoutsAsync()
        {
            var client = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var untilDate = DateOnly.Parse("25/06/2024");
            var days = await _workoutRepository.GetDaysFromLastSessionAsync(client, untilDate);

            Assert.Null(days);
        }

        [Fact]
        public async Task TestUpdateWorkoutAsync()
        {
            var workout = new Workout
            {
                ClientName = "rob",
                WorkoutTitle = "old title",
                SessionDate = DateOnly.Parse("19/06/2024"),
                Duration = 45
            };
            await _context.Workouts.AddAsync(workout);
            await _unitOfWork.Complete();

            _workoutRepository.UpdateWorkout(workout, "new title", DateOnly.Parse("20/06/2024"), 60, new DateTime(2024, 6, 20, 9, 0, 0, DateTimeKind.Utc));
            await _unitOfWork.Complete();

            Assert.Equal("new title", workout.WorkoutTitle);
            Assert.Equal(DateOnly.Parse("20/06/2024"), workout.SessionDate);
            Assert.Equal(60, workout.Duration);
        }

        [Fact]
        public async Task TestUpdateWorkoutSetsStartAndEndFromTheDurationAsync()
        {
            var workout = new Workout { ClientName = "rob", WorkoutTitle = "session", SessionDate = new DateOnly(2026, 11, 10), Duration = 45 };
            await _context.Workouts.AddAsync(workout);
            await _unitOfWork.Complete();
            var start = new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc);

            _workoutRepository.UpdateWorkout(workout, "session", new DateOnly(2026, 11, 10), 60, start);
            await _unitOfWork.Complete();

            Assert.Equal(start, workout.StartDateTime);
            Assert.Equal(start.AddMinutes(60), workout.EndDateTime);
        }

        [Fact]
        public async Task TestGetTrainerAverageWorkoutDurationSinceAsyncAveragesRecentWorkoutsAsync()
        {
            var trainer = new Trainer { FirstName = "john", Surname = "doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();
            var client = new Client { FirstName = "rob", Role = UserRole.Client, TrainerId = trainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 4 };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var fromDate = new DateOnly(2026, 11, 1);
            await _workoutRepository.AddWorkoutAsync(client, "recent", fromDate.AddDays(2), 40);
            await _workoutRepository.AddWorkoutAsync(client, "recent", fromDate.AddDays(5), 50);
            await _workoutRepository.AddWorkoutAsync(client, "too old", fromDate.AddDays(-1), 120);
            await _workoutRepository.AddWorkoutAsync(client, "no duration", fromDate.AddDays(3), 0);
            await _unitOfWork.Complete();

            var average = await _workoutRepository.GetTrainerAverageWorkoutDurationSinceAsync(trainer.Id, fromDate);

            Assert.Equal(45, average);
        }

        [Fact]
        public async Task TestGetTrainerAverageWorkoutDurationSinceAsyncReturnsNullWithNoWorkoutsAsync()
        {
            var average = await _workoutRepository.GetTrainerAverageWorkoutDurationSinceAsync(999, new DateOnly(2026, 11, 1));

            Assert.Null(average);
        }

        [Fact]
        public async Task TestCalculateClientMeanWorkoutDurationAsync()
        {
            var client = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            await _context.Workouts.AddAsync(new Workout { WorkoutTitle = "workout 1", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("15/06/2024"), Duration = 40 });
            await _context.Workouts.AddAsync(new Workout { WorkoutTitle = "workout 2", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("17/06/2024"), Duration = 50 });
            await _context.Workouts.AddAsync(new Workout { WorkoutTitle = "workout 3" , ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("19/06/2024"), Duration = 60 });
            await _context.Workouts.AddAsync(new Workout { WorkoutTitle = "workout 4", ClientName = "rob", ClientId = client.Id, SessionDate = DateOnly.Parse("25/06/2024"), Duration = 70 });
            await _unitOfWork.Complete();

            var tillDate = DateOnly.Parse("20/06/2024");
            var meanDuration = await _workoutRepository.CalculateClientMeanWorkoutDurationAsync(client, tillDate);

            Assert.Equal(50, meanDuration);
        }

        [Fact]
        public async Task TestCalculateClientMeanWorkoutDurationReturnsZeroWhenNoWorkoutsAsync()
        {
            var client = new Client 
            { 
                Role = UserRole.Client, 
                FirstName = "rob", 
                CurrentBlockSession = 1, 
                TotalBlockSessions = 4, 
                Workouts = [] 
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var tillDate = DateOnly.Parse("20/06/2024");
            var meanDuration = await _workoutRepository.CalculateClientMeanWorkoutDurationAsync(client, tillDate);

            Assert.Equal(0, meanDuration);
        }
    }
}


