using DanceSchool.App.Abstractions;

namespace DanceSchool.App.Infrastructure.Notifications.Sms;

/// <summary>Concrete factory of the SMS family. The products are internal: this factory is the only way to get them.</summary>
public class SmsNotificationFactory : INotificationFactory
{
    private readonly TextWriter _output;

    public SmsNotificationFactory(TextWriter output)
    {
        _output = output;
    }

    public INotificationSender CreateSender() => new SmsNotificationSender(_output);
    public IMessageFormatter CreateFormatter() => new SmsMessageFormatter();
}
