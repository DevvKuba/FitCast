namespace ClientDashboard_API.Helpers.Messages
{
    public static class WorkoutMessages
    {
        public const string WorkoutsLoaded = "Workouts loaded.";

        public const string NoWorkoutsFound = "No workouts found.";

        public const string WorkoutNotFound = "Workout not found.";

        public const string NotAuthorisedToView = "You're not authorised to view this client's workouts.";

        public const string NotAuthorisedToAdd = "You're not authorised to add a workout for this client.";

        public const string NotAuthorisedToUpdate = "You're not authorised to update this workout.";

        public const string NotAuthorisedToRemove = "You're not authorised to remove this workout.";

        public const string FutureSession = "Workouts can only be logged for sessions that have already started.";

        public const string LockedWorkout = "Workouts from closed months can't be added, changed or removed, as that month's analytics are final.";

        public const string AddFailed = "The workout couldn't be added. Please try again.";

        public const string QuickAddFailed = "The quick add couldn't be saved. Please try again.";

        public const string UpdateFailed = "The workout couldn't be updated. Please try again.";

        public const string RemoveFailed = "The workout couldn't be removed. Please try again.";

        public static string Added(string clientName)
        {
            return $"Workout added for {CommonMessages.DisplayName(clientName)}.";
        }

        public static string QuickAdded(string clientName)
        {
            return $"Session logged for {CommonMessages.DisplayName(clientName)}.";
        }

        public static string Updated(string workoutTitle)
        {
            return $"{workoutTitle} updated.";
        }

        public static string Removed(string workoutTitle)
        {
            return $"{workoutTitle} removed.";
        }
    }
}
