namespace ClientDashboard_API.Helpers.Messages
{
    public static class TrainerMessages
    {
        public const string ProfileLoaded = "Profile loaded.";

        public const string ProfileUpdated = "Your profile has been updated.";

        public const string ProfileUpdateFailed = "Your profile couldn't be updated. Please try again.";

        public const string SupportedTimeZoneRequired = "Choose a supported time zone.";

        public const string ClientAssignFailed = "The client couldn't be assigned to you. Please try again.";

        public const string AutoPaymentNeedsPricing = "Set your default currency and average session price in your profile first.";

        public const string AutoPaymentSettingUpdated = "Automatic payment setting updated.";

        public const string AutoPaymentSettingUpdateFailed = "The automatic payment setting couldn't be updated. Please try again.";

        public const string AutoPaymentSettingLoaded = "Automatic payment setting loaded.";

        public const string AnalyticsLoaded = "Analytics loaded.";

        public const string NoAnalyticsForMonth = "No analytics were recorded for that month.";

        public const string AnalyticsMonthsLoaded = "Analytics months loaded.";

        public const string AccountDeleted = "Your account has been deleted.";

        public const string AccountDeleteFailed = "Your account couldn't be deleted. Please try again.";

        public static string ClientAssigned(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)} is now assigned to you.";
        }
    }
}
