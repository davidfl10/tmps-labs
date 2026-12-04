namespace DanceSchool.App.Abstractions;

/// <summary>
/// Abstract Factory: creates a family of notification objects that must match each other -
/// the sender of a channel and the formatter that writes messages fitting that channel.
/// A client receives one factory, so it can never pair an SMS sender with e-mail-sized messages.
/// </summary>
public interface INotificationFactory
{
    INotificationSender CreateSender();
    IMessageFormatter CreateFormatter();
}
