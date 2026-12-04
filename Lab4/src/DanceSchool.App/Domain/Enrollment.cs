using DanceSchool.App.Domain.Events;
using DanceSchool.App.Domain.Schedule;
using DanceSchool.App.Domain.States;
using DanceSchool.App.Domain.Subscriptions;

namespace DanceSchool.App.Domain;

/// <summary>
/// State - Context: every action is delegated to the current <see cref="IEnrollmentState"/>, which decides whether it is
/// allowed and which state comes next. Observer - each transition is published to <see cref="IEnrollmentEvents"/>.
/// </summary>
public class Enrollment
{
    private readonly IEnrollmentEvents _events;
    private IEnrollmentState _state = new PendingPaymentState();

    public Enrollment(
        Student student, IScheduleComponent booking, ISubscription subscription, decimal finalPrice, DateTime enrolledAt,
        IEnrollmentEvents events)
    {
        Student = student;
        Booking = booking;
        Subscription = subscription;
        FinalPrice = finalPrice;
        EnrolledAt = enrolledAt;
        _events = events;
    }

    public Student Student { get; }

    /// <summary>What was booked: a single class or a whole course (Composite).</summary>
    public IScheduleComponent Booking { get; }

    public ISubscription Subscription { get; }
    public decimal FinalPrice { get; }
    public DateTime EnrolledAt { get; }
    public int ClassesAttended { get; private set; }
    public EnrollmentStatus Status => _state.Status;

    public void Pay() => _state.Pay(this);
    public void RefundPayment() => _state.RefundPayment(this);
    public void CheckIn() => _state.CheckIn(this);
    public void UndoCheckIn() => _state.UndoCheckIn(this);
    public void Freeze() => _state.Freeze(this);
    public void Resume() => _state.Resume(this);
    public void Cancel() => _state.Cancel(this);

    // Used only by the states.
    internal void TransitionTo(IEnrollmentState next)
    {
        var from = _state.Status;
        _state = next;
        _events.Publish(new EnrollmentStatusChange(this, from, next.Status));
    }

    internal void AddAttendance() => ClassesAttended++;

    internal void RemoveAttendance()
    {
        if (ClassesAttended == 0)
            throw new EnrollmentException($"{Student.FullName} has no check-in to undo.");

        ClassesAttended--;
    }
}
