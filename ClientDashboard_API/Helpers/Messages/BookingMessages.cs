namespace ClientDashboard_API.Helpers.Messages
{
    public static class BookingMessages
    {
        public const string RangeMustBeUtc = "The calendar range must be given in UTC.";

        public const string RangeEndBeforeStart = "The end of the calendar range must be after its start.";

        public static readonly string RangeTooLong = $"The calendar range can't be longer than {BookedSessionSlotHelper.MaxRangeDays} days.";

        public const string SessionsLoaded = "Sessions loaded.";

        public const string SessionNotFound = "Session not found.";

        public const string SessionClientNotFound = "The session's client couldn't be found.";

        public const string NotAuthorisedToBook = "You're not authorised to book sessions for this client.";

        public const string SyncedSession = "This session has been logged as a workout. Manage it from Client Workouts.";

        public const string SessionRemoved = "Session removed.";

        public const string SessionRemoveFailed = "The session couldn't be removed. Please try again.";

        public const string SessionCancelled = "Session cancelled.";

        public const string SessionRestored = "Session restored.";

        public const string CancellationFailed = "The session's cancellation couldn't be saved. Please try again.";

        public const string CalendarSyncOff = "Calendar sync is off.";

        public const string SeriesLoaded = "Recurring sessions loaded.";

        public const string SeriesNotFound = "Recurring session not found.";

        public const string SeriesClientNotFound = "The recurring session's client couldn't be found.";

        public const string NotAuthorisedToCreateSeries = "You're not authorised to create recurring sessions for this client.";

        public static string SessionBooked(string clientName)
        {
            return $"Session booked for {CommonMessages.DisplayName(clientName)}.";
        }

        public static string SessionBookFailed(string clientName)
        {
            return $"The session for {CommonMessages.DisplayName(clientName)} couldn't be booked. Please try again.";
        }

        public static string SessionUpdated(string clientName)
        {
            return $"Session updated for {CommonMessages.DisplayName(clientName)}.";
        }

        public static string SessionUpdateFailed(string clientName)
        {
            return $"The session for {CommonMessages.DisplayName(clientName)} couldn't be updated. Please try again.";
        }

        public static string SeriesCreated(string title)
        {
            return $"{title} created.";
        }

        public static string SeriesCreateFailed(string title)
        {
            return $"{title} couldn't be created. Please try again.";
        }

        public static string SeriesUpdated(string title)
        {
            return $"{title} updated.";
        }

        public static string SeriesUpdateFailed(string title)
        {
            return $"{title} couldn't be updated. Please try again.";
        }

        public static string SeriesDeleted(string title)
        {
            return $"{title} deleted.";
        }

        public static string SeriesDeleteFailed(string title)
        {
            return $"{title} couldn't be deleted. Please try again.";
        }
    }
}
