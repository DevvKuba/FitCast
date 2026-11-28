namespace ClientDashboard_API.Helpers.Messages
{
    public static class PaymentMessages
    {
        public const string PaymentsLoaded = "Payments loaded.";

        public const string PaymentNotFound = "Payment not found.";

        public const string NotAuthorisedToView = "You're not authorised to view this client's payments.";

        public const string NotAuthorisedToAdd = "You're not authorised to add a payment for this client.";

        public const string NotAuthorisedToUpdate = "You're not authorised to update this payment.";

        public const string NotAuthorisedToRemove = "You're not authorised to remove this payment.";

        public const string AddFailed = "The payment couldn't be added. Please try again.";

        public const string UpdateFailed = "The payment couldn't be updated. Please try again.";

        public const string RemoveFailed = "The payment couldn't be removed. Please try again.";

        public const string AllPaymentsShown = "All payments are visible again.";

        public const string ShowAllFailed = "Payments couldn't be made visible. Please try again.";

        public const string NoOldPaymentsToFilter = "There are no old payments to filter.";

        public const string FilterFailed = "Old payments couldn't be filtered. Please try again.";

        public static string Added(string clientName, decimal amount, string currency)
        {
            return $"Payment of {amount:0.##} {currency} added for {CommonMessages.DisplayName(clientName)}.";
        }

        public static string Updated(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)}'s payment updated.";
        }

        public static string Removed(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)}'s payment removed.";
        }

        public static string OldPaymentsFiltered(int count)
        {
            return count == 1 ? "1 old payment filtered." : $"{count} old payments filtered.";
        }
    }
}
