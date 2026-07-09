using Microsoft.EntityFrameworkCore;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.Entities.Interfaces;
using SubTrackerPro.Server.Entities.Services;

namespace SubTrackerPro.Server.Services;

public class SubscriptionNotificationService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<SubscriptionNotificationService> _logger;

    public SubscriptionNotificationService(IServiceProvider services, ILogger<SubscriptionNotificationService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAndSendNotificationsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chyba při odesílání notifikací o platbách.");
            }

            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task CheckAndSendNotificationsAsync()
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var users = await db.Users
            .Where(u => u.EmailNotificationsEnabled && !u.IsDeactivated)
            .ToListAsync();

        foreach (var user in users)
        {
            var subscriptions = await db.Subscriptions
                .Where(s => s.UserId == user.Id && s.IsActive)
                .ToListAsync();

            foreach (var sub in subscriptions)
            {
                var daysUntil = (sub.NextBillingDate.Date - DateTime.Today).Days;

                if (daysUntil == user.NotificationDaysBefore)
                {
                    var (subject, body) = EmailTemplates.UpcomingPayment(
                        user.PreferredLanguage, user.DisplayName, sub.Name, sub.Amount, sub.Currency, daysUntil);

                    await emailService.SendEmailAsync(user.Email!, subject, body);
                    _logger.LogInformation("Odesláno upozornění na platbu {Sub} uživateli {Email}", sub.Name, user.Email);
                }
            }
        }
    }
}