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

        public static (string Subject, string Body) Welcome(string lang, string displayName) =>
        lang == "en"
        ? ("Welcome to SubTrackerPro!",
           $"Hello {displayName},<br><br>Thanks for signing up! You can now start tracking your subscriptions and never miss a payment again.<br><br>Happy tracking!")
        : ("Vítejte v SubTrackerPro!",
           $"Dobrý den {displayName},<br><br>Děkujeme za registraci! Teď můžete začít sledovat svá předplatná a už vám nikdy neunikne žádná platba.<br><br>Přejeme příjemné používání!");

        public static (string Subject, string Body) PasswordChanged(string lang, string displayName) =>
        lang == "en"
        ? ("Your password was changed",
           $"Hello {displayName},<br><br>Your account password was just changed. If this wasn't you, please contact us immediately and reset your password.")
        : ("Vaše heslo bylo změněno",
           $"Dobrý den {displayName},<br><br>Heslo k vašemu účtu bylo právě změněno. Pokud jste to nebyli vy, neprodleně nás kontaktujte a resetujte si heslo.");

        public static (string Subject, string Body) EmailChanged(string lang, string displayName, string newEmail) =>
            lang == "en"
                ? ("Your e-mail address was changed",
                   $"Hello {displayName},<br><br>Your account e-mail was changed to {newEmail}. If this wasn't you, please contact us immediately.")
                : ("Váš e-mail byl změněn",
                   $"Dobrý den {displayName},<br><br>E-mail vašeho účtu byl změněn na {newEmail}. Pokud jste to nebyli vy, neprodleně nás kontaktujte.");

        public static (string Subject, string Body) UpcomingPayment(string lang, string displayName, string subName, decimal amount, string currency, int daysUntil) =>
        lang == "en"
        ? ($"Upcoming payment: {subName}",
           $"Hello {displayName},<br><br>Your subscription <strong>{subName}</strong> ({amount:N0} {currency}) will renew in {daysUntil} day(s).<br><br>Manage your subscriptions in SubTrackerPro.")
        : ($"Blížící se platba: {subName}",
           $"Dobrý den {displayName},<br><br>Vaše předplatné <strong>{subName}</strong> ({amount:N0} {currency}) se obnoví za {daysUntil} den(dní).<br><br>Spravujte svá předplatná v SubTrackerPro.");

        public static (string Subject, string Body) ShareInvite(string lang, string ownerName, string subName, string link) =>
        lang == "en"
        ? ($"{ownerName} invited you to share {subName}",
           $"Hello,<br><br>{ownerName} invited you to share the subscription <strong>{subName}</strong> on SubTrackerPro.<br><br>" +
           $"<a href=\"{link}\">View invitation</a>")
        : ($"{ownerName} vás pozval ke sdílení {subName}",
           $"Dobrý den,<br><br>{ownerName} vás pozval ke sdílení předplatného <strong>{subName}</strong> v SubTrackerPro.<br><br>" +
           $"<a href=\"{link}\">Zobrazit pozvánku</a>");

        public static (string Subject, string Body) NewTicketNotification(string lang, string ticketSubject, string category, string userEmail, string description, string? pageUrl) =>
        lang == "en"
        ? ($"New: {ticketSubject}",
           $"New {category} from {userEmail}<br>Page: {pageUrl}<br><br>{description}")
        : ($"Nové: {ticketSubject}",
           $"Nový podnět ({category}) od {userEmail}<br>Stránka: {pageUrl}<br><br>{description}");

        public static (string Subject, string Body) GroupInvite(string lang, string ownerName, string groupName, string link) =>
            lang == "en"
                ? ($"{ownerName} invited you to a group: {groupName}",
                   $"Hello,<br><br>{ownerName} invited you to join the group <strong>{groupName}</strong> on SubTrackerPro.<br><br><a href=\"{link}\">View group</a>")
                : ($"{ownerName} vás pozval do skupiny {groupName}",
                   $"Dobrý den,<br><br>{ownerName} vás pozval do skupiny <strong>{groupName}</strong> v SubTrackerPro.<br><br><a href=\"{link}\">Zobrazit skupinu</a>");

        public static (string Subject, string Body) GroupMemberLeft(string lang, string groupName, string memberEmail) =>
            lang == "en"
                ? ($"{memberEmail} left {groupName}",
                   $"{memberEmail} left the group <strong>{groupName}</strong>. Their share of shared subscriptions has been reassigned to the owner, who may redistribute it.")
                : ($"{memberEmail} opustil(a) skupinu {groupName}",
                   $"{memberEmail} opustil(a) skupinu <strong>{groupName}</strong>. Jeho/její podíl na sdílených předplatných byl přesunut na vlastníka, který jej může znovu rozdělit.");

        public static (string Subject, string Body) GroupDeleted(string lang, string groupName) =>
    lang == "en"
        ? ($"Group deleted: {groupName}",
           $"Hello,<br><br>The group <strong>{groupName}</strong> has been deleted by its owner. " +
           $"Any subscriptions shared within the group are no longer linked to it.")
        : ($"Skupina byla smazána: {groupName}",
           $"Dobrý den,<br><br>Skupina <strong>{groupName}</strong> byla smazána jejím vlastníkem. " +
           $"Předplatná sdílená v této skupině k ní již nejsou navázána.");

        public static (string Subject, string Body) NewDeviceLogin(string lang, string displayName, string? ipAddress, string? userAgent) =>
    lang == "en"
        ? ("New sign-in to your account",
           $"Hello {displayName},<br><br>Your account was just accessed from a new device.<br>IP: {ipAddress}<br>Device: {userAgent}<br><br>If this wasn't you, please change your password immediately and review your active sessions.")
        : ("Nové přihlášení k vašemu účtu",
           $"Dobrý den {displayName},<br><br>K vašemu účtu se právě přihlásilo nové zařízení.<br>IP adresa: {ipAddress}<br>Zařízení: {userAgent}<br><br>Pokud jste to nebyli vy, ihned si změňte heslo a zkontrolujte aktivní přihlášení.");

    }
}
