using DanceSchool.App.Abstractions;
using DanceSchool.App.Infrastructure.Notifications.Email;
using MimeKit;

namespace DanceSchool.App.Infrastructure.Notifications.MimeKitEmail;

/// <summary>
/// Abstract Factory (Lab 2) creating the Adapter (Lab 3): a new notification family added without changing
/// any existing class. It writes e-mail-style text, so it reuses the e-mail formatter.
/// </summary>
public class MimeKitEmailNotificationFactory : INotificationFactory
{
    public const string SchoolAddress = "office@dance-school.md";
    public const string Subject = "Dance School";

    private readonly string _outboxDirectory;
    private readonly TextWriter _log;

    public MimeKitEmailNotificationFactory(string outboxDirectory, TextWriter log)
    {
        _outboxDirectory = outboxDirectory;
        _log = log;
    }

    public INotificationSender CreateSender() =>
        new MimeKitEmailSender(new MailboxAddress("Dance School", SchoolAddress), Subject, _outboxDirectory, _log);

    public IMessageFormatter CreateFormatter() => new EmailMessageFormatter();
}
