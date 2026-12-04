using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain.Events;

namespace DanceSchool.App.Services.Observers;

/// <summary>
/// Concrete observer: tells the student about the change through one notification channel. The channel is a whole
/// family from an <see cref="INotificationFactory"/> (Lab 2), e.g. e-mail through the MimeKit Adapter (Lab 3) or SMS.
/// </summary>
public class StudentNotifier : IEnrollmentObserver
{
    private readonly INotificationSender _sender;
    private readonly IMessageFormatter _messages;

    public StudentNotifier(INotificationFactory channel)
    {
        _sender = channel.CreateSender();
        _messages = channel.CreateFormatter();
    }

    public void OnStatusChanged(EnrollmentStatusChange change) =>
        _sender.Send(change.Enrollment.Student, _messages.StatusChanged(change.Enrollment));
}
