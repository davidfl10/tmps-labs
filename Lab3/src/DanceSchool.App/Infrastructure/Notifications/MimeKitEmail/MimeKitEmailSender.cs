using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;
using MimeKit;

namespace DanceSchool.App.Infrastructure.Notifications.MimeKitEmail;

/// <summary>
/// Adapter: lets the services send real e-mails through MimeKit, a third-party library with its own model
/// (<see cref="MimeMessage"/>, <see cref="MailboxAddress"/>, <see cref="TextPart"/>), while they keep calling
/// <see cref="INotificationSender.Send"/> as before. The finished message is saved as a standard .eml file
/// in an outbox folder (an SMTP pickup directory), from where any mail server can deliver it.
/// </summary>
internal sealed class MimeKitEmailSender : INotificationSender
{
    private readonly MailboxAddress _from;
    private readonly string _subject;
    private readonly string _outboxDirectory;
    private readonly TextWriter _log;

    public MimeKitEmailSender(MailboxAddress from, string subject, string outboxDirectory, TextWriter log)
    {
        _from = from;
        _subject = subject;
        _outboxDirectory = outboxDirectory;
        _log = log;
    }

    public void Send(Student recipient, string message)
    {
        // Translate our call (a Student and a plain string) into the library's model.
        var email = new MimeMessage();
        email.From.Add(_from);
        email.To.Add(new MailboxAddress(recipient.FullName, recipient.Email));
        email.Subject = _subject;
        email.Body = new TextPart("plain") { Text = message };

        Directory.CreateDirectory(_outboxDirectory);
        var fileName = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.eml";
        email.WriteTo(Path.Combine(_outboxDirectory, fileName));

        _log.WriteLine($"    [EMAIL via MimeKit -> {recipient.Email}] {message}");
    }
}
