using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Schedule;
using DanceSchool.App.Domain.Subscriptions;

namespace DanceSchool.App.Services.FrontDesk.Commands;

/// <summary>Concrete command. Receiver: <see cref="EnrollmentService"/>. Undo withdraws the booking it made.</summary>
public class EnrollCommand : IUndoableCommand
{
    private readonly EnrollmentService _receiver;
    private readonly int _studentId;
    private readonly IScheduleComponent _booking;
    private readonly ISubscription _subscription;
    private Enrollment? _enrollment;

    public EnrollCommand(EnrollmentService receiver, int studentId, IScheduleComponent booking, ISubscription subscription)
    {
        _receiver = receiver;
        _studentId = studentId;
        _booking = booking;
        _subscription = subscription;
    }

    public string Description => $"enroll student #{_studentId} in '{_booking.Name}' with {_subscription.Name}";

    public void Execute() => _enrollment = _receiver.Enroll(_studentId, _booking, _subscription);

    public void Undo() => _receiver.Withdraw(_enrollment ?? throw new InvalidOperationException("Not executed yet."));
}
