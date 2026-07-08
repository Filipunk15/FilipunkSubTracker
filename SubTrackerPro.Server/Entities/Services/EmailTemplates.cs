namespace SubTrackerPro.Server.Entities.Services
{
    public static class EmailTemplates
    {
        public static (string Subject, string Body) EmailConfirmation(string lang, string displayName, string link) =>
            lang == "en"
                ? ("Confirm your e-mail – SubTrackerPro",
                   $"Hello {displayName},<br><br>Please confirm your e-mail by clicking the link below:<br>" +
                   $"<a href=\"{link}\">{link}</a>")
                : ("Potvrďte svůj e-mail – SubTrackerPro",
                   $"Dobrý den {displayName},<br><br>Pro potvrzení e-mailu klikněte na odkaz níže:<br>" +
                   $"<a href=\"{link}\">{link}</a>");

        public static (string Subject, string Body) PasswordReset(string lang, string displayName, string link) =>
            lang == "en"
                ? ("Password reset – SubTrackerPro",
                   $"Hello {displayName},<br><br>Click the link below to set a new password:<br>" +
                   $"<a href=\"{link}\">{link}</a><br><br>If you didn't request this, ignore this e-mail.")
                : ("Reset hesla – SubTrackerPro",
                   $"Dobrý den {displayName},<br><br>Pro nastavení nového hesla klikněte na odkaz níže:<br>" +
                   $"<a href=\"{link}\">{link}</a><br><br>Pokud jste o reset nežádali, tento e-mail ignorujte.");

        public static (string Subject, string Body) EmailChange(string lang, string displayName, string link) =>
            lang == "en"
                ? ("Confirm your new e-mail – SubTrackerPro",
                   $"Hello {displayName},<br><br>You requested to change your e-mail address. Confirm it by clicking the link below:<br>" +
                   $"<a href=\"{link}\">{link}</a><br><br>If you didn't request this, ignore this e-mail.")
                : ("Potvrďte změnu e-mailu – SubTrackerPro",
                   $"Dobrý den {displayName},<br><br>Požádali jste o změnu e-mailu na tuto adresu. Pro potvrzení klikněte na odkaz níže:<br>" +
                   $"<a href=\"{link}\">{link}</a><br><br>Pokud jste o změnu nežádali, tento e-mail ignorujte.");
    }
}
