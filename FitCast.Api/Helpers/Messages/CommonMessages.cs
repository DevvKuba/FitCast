namespace FitCast.Api.Helpers.Messages
{
    // Trainer-facing response messages shared across areas. Messages never contain ids, exception text or raw timestamps.
    public static class CommonMessages
    {
        public const string ClientNotFound = "Client not found.";

        public const string TrainerNotFound = "Trainer not found.";

        public const string UserNotFound = "Account not found.";

        public const string TooManyRequests = "Too many attempts. Please wait a few minutes and try again.";

        public static string ClientsTrainerNotFound(string clientName)
        {
            return $"{DisplayName(clientName)}'s trainer couldn't be found.";
        }

        // Names are stored in lower case, so they're capitalised before going into a sentence
        public static string DisplayName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "this client";
            return char.ToUpper(name[0]) + name.Substring(1);
        }
    }
}
