using DanceSchool.App.Abstractions;

namespace DanceSchool.App.Infrastructure.Notifications.Email;

/// <summary>Concrete factory of the e-mail family. The products are internal: this factory is the only way to get them.</summary>
public class EmailNotificationFactory : INotificationFactory
{
    private readonly TextWriter _output;

    public EmailNotificationFactory(TextWriter output)
    {
        _output = output;
    }

    public INotificationSender CreateSender() => new EmailNotificationSender(_output);
    public IMessageFormatter CreateFormatter() => new EmailMessageFormatter();
}
