using System.Net;

namespace FitCast.Api.Helpers
{
    public static class BrandedEmailHelper
    {
        public const string VerificationSubject = "Verify your email for FitCast";

        public const string PasswordResetSubject = "Reset your FitCast password";

        private const string LogoUrl = "https://fitcast.uk/assets/images/fitcast-email-logo.png";

        private const string FooterTagline = "FitCast · Session and revenue tracking for personal trainers";

        public static string BuildVerificationEmail(string firstName, string verificationLink)
        {
            return BuildEmail(
                "Confirm your email",
                firstName,
                "Thanks for signing up to FitCast. Confirm this is your email address to finish setting up your account.",
                "Verify email",
                verificationLink,
                "This link expires in 24 hours. If you didn't create a FitCast account, you can ignore this email.");
        }

        public static string BuildPasswordResetEmail(string firstName, string resetLink)
        {
            return BuildEmail(
                "Reset your password",
                firstName,
                "We received a request to reset the password for your FitCast account. Choose a new one with the button below.",
                "Reset password",
                resetLink,
                "This link expires in 24 hours and can only be used once. If you didn't ask for a reset, ignore this email. Your password won't change.");
        }

        private static string BuildEmail(string heading, string firstName, string message, string buttonLabel, string link, string footnote)
        {
            string safeName = WebUtility.HtmlEncode(firstName);
            string safeLink = WebUtility.HtmlEncode(link);

            return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1"">
<title>{heading}</title>
</head>
<body style=""margin:0; padding:0; background-color:#F6F8FB;"">
<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""background-color:#F6F8FB;"">
<tr>
<td align=""center"" style=""padding:32px 16px; font-family:'Hanken Grotesk', Arial, Helvetica, sans-serif; color:#0F1E3D;"">
<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""max-width:560px;"">
<tr>
<td style=""background-color:#0F1E3D; border-radius:10px 10px 0 0; padding:18px 28px;"">
<table role=""presentation"" cellpadding=""0"" cellspacing=""0"" border=""0"">
<tr>
<td style=""vertical-align:middle; padding-right:10px;""><img src=""{LogoUrl}"" width=""32"" height=""32"" alt=""FitCast"" style=""display:block; border:0;""></td>
<td style=""vertical-align:middle; color:#FFFFFF; font-size:19px; font-weight:700; letter-spacing:-0.01em;"">FitCast</td>
</tr>
</table>
</td>
</tr>
<tr>
<td style=""background-color:#FFFFFF; border:1px solid #E3E8EF; border-top:0; border-radius:0 0 10px 10px; padding:32px 28px;"">
<h1 style=""margin:0 0 12px; font-size:22px; line-height:1.3; font-weight:700; color:#0F1E3D;"">{heading}</h1>
<p style=""margin:0; font-size:15px; line-height:1.6; color:#3A4556;"">Hi {safeName},<br>{message}</p>
<table role=""presentation"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""margin:24px 0;"">
<tr>
<td style=""background-color:#0058BE; border-radius:8px;""><a href=""{safeLink}"" style=""display:inline-block; padding:12px 24px; font-size:15px; font-weight:600; color:#FFFFFF; text-decoration:none;"">{buttonLabel}</a></td>
</tr>
</table>
<p style=""margin:0; font-size:13px; line-height:1.6; color:#5B6676;"">{footnote}</p>
<p style=""margin:24px 0 0; padding-top:16px; border-top:1px solid #E3E8EF; font-size:12px; line-height:1.6; color:#5B6676;"">Button not working? Paste this link into your browser:<br><a href=""{safeLink}"" style=""color:#0058BE; word-break:break-all;"">{safeLink}</a></p>
</td>
</tr>
<tr>
<td align=""center"" style=""padding:16px 0 0; font-size:12px; color:#5B6676;"">{FooterTagline}</td>
</tr>
</table>
</td>
</tr>
</table>
</body>
</html>";
        }
    }
}
