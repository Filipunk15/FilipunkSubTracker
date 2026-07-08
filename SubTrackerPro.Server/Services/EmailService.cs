using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SubTrackerPro.Server.Entities.Configuration;
using SubTrackerPro.Server.Entities.Interfaces;

namespace SubTrackerPro.Server.Services;

public class SmtpEmailService : IEmailService
{
    private readonly SmtpConfiguration _config;

    public SmtpEmailService(IOptions<SmtpConfiguration> options)
    {
        _config = options.Value;
    }

    public async Task SendEmailAsync(string to, string subject, string htmlBody)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_config.FromName, _config.FromEmail));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;

        var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };
        message.Body = bodyBuilder.ToMessageBody();

        using var client = new MailKit.Net.Smtp.SmtpClient();
        await client.ConnectAsync(_config.Host, _config.Port, SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(_config.Username, _config.Password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}