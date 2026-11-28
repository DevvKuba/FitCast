namespace ClientDashboard_API.Helpers.Messages
{
    public static class ClientMessages
    {
        public const string ClientsLoaded = "Clients loaded.";

        public const string NoClientsFound = "No clients found.";

        public const string ClientNameLoaded = "Client name loaded.";

        public const string NotAuthorisedToView = "You're not authorised to view this client.";

        public const string NotAuthorisedToUpdate = "You're not authorised to update this client.";

        public const string NotAuthorisedToUnassign = "You're not authorised to unassign this client.";

        public const string NotAuthorisedToRemove = "You're not authorised to remove this client.";

        public static string NotesSaved(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)}'s notes saved.";
        }

        public static string NotesSaveFailed(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)}'s notes couldn't be saved. Please try again.";
        }

        public static string Added(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)} added.";
        }

        public static string AddFailed(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)} couldn't be added. Please try again.";
        }

        public static string Updated(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)}'s details updated.";
        }

        public static string UpdateFailed(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)}'s details couldn't be updated. Please try again.";
        }

        public static string Unassigned(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)} is no longer assigned to you.";
        }

        public static string UnassignFailed(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)} couldn't be unassigned. Please try again.";
        }

        public static string Removed(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)} removed.";
        }

        public static string RemoveFailed(string clientName)
        {
            return $"{CommonMessages.DisplayName(clientName)} couldn't be removed. Please try again.";
        }
    }
}
