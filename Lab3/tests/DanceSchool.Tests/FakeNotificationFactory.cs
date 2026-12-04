using DanceSchool.App.Abstractions;
using DanceSchool.App.Infrastructure.Notifications.Email;

namespace DanceSchool.Tests;

/// <summary>Test family: records messages instead of delivering them, worded like e-mails.</summary>
public class FakeNotificationFactory : INotificationFactory
{
    private readonly IMessageFormatter _formatter = new EmailNotificationFactory(TextWriter.Null).CreateFormatter();

    public FakeNotificationSender Sender { get; } = new();

    public INotificationSender CreateSender() => Sender;
    public IMessageFormatter CreateFormatter() => _formatter;
}
