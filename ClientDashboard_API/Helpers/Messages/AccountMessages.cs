namespace ClientDashboard_API.Helpers.Messages
{
    public static class AccountMessages
    {
        // The same message for an unknown email and a wrong password, so login doesn't reveal which emails have accounts
        public const string InvalidCredentials = "The email or password is incorrect.";

        public const string EmailNotVerified = "Verify your email before logging in. You can resend the verification email below.";

        public const string LoggedIn = "Logged in.";

        public const string EmailAlreadyInUse = "That email is already in use.";

        public const string PhoneNumberAlreadyInUse = "That phone number is already in use.";

        public const string RegisteredAsClient = "You're registered as a client.";

        public const string ClientLinkFailed = "Your account couldn't be linked to your trainer. Please try again.";

        public const string ClientLinkDetailsMissing = "Your trainer and client details are missing. Please verify them again.";

        public const string VerificationTokenNotFound = "This verification link isn't valid.";

        public const string VerificationTokenExpired = "This verification link has expired. Please request a new one.";

        public const string EmailVerified = "Your email has been verified.";

        public const string EmailAlreadyVerified = "This email is already verified.";

        public const string VerificationEmailSent = "Verification email sent.";

        public const string PasswordResetEmailSent = "Password reset email sent.";

        public const string ResetTokenNotFound = "This password reset link isn't valid.";

        public const string NewPasswordMatchesCurrent = "Your new password can't be the same as your current one.";

        public const string ResetTokenInvalid = "This password reset link isn't valid or has expired.";

        public const string PasswordUpdateFailed = "Your password couldn't be updated. Please try again.";

        public const string PasswordChanged = "Your password has been changed.";

        public static string TrainerRegistered(string trainerName)
        {
            return $"Welcome, {CommonMessages.DisplayName(trainerName)}. Your account has been created.";
        }

        public static string TrainerNotFoundForClient(string clientName)
        {
            return $"No trainer was found for {CommonMessages.DisplayName(clientName)}.";
        }

        public static string ClientNotUnderTrainer(string clientName)
        {
            return $"Your trainer doesn't have a client called {CommonMessages.DisplayName(clientName)}.";
        }

        public static string ClientVerified(string clientName, string trainerName)
        {
            return $"{CommonMessages.DisplayName(clientName)} found under {CommonMessages.DisplayName(trainerName)}.";
        }
    }
}
