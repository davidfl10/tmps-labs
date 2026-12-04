namespace DanceSchool.App.Domain.States;

/// <summary>
/// Base of the concrete states: every action is forbidden unless a state overrides it,
/// so each state lists only the transitions it allows.
/// </summary>
public abstract class EnrollmentState : IEnrollmentState
{
    public abstract EnrollmentStatus Status { get; }

    public virtual void Pay(Enrollment enrollment) => throw Forbidden("pay for", enrollment);
    public virtual void RefundPayment(Enrollment enrollment) => throw Forbidden("refund", enrollment);
    public virtual void CheckIn(Enrollment enrollment) => throw Forbidden("check in with", enrollment);
    public virtual void UndoCheckIn(Enrollment enrollment) => throw Forbidden("undo a check-in of", enrollment);
    public virtual void Freeze(Enrollment enrollment) => throw Forbidden("freeze", enrollment);
    public virtual void Resume(Enrollment enrollment) => throw Forbidden("resume", enrollment);
    public virtual void Cancel(Enrollment enrollment) => throw Forbidden("cancel", enrollment);

    /// <summary>Shared by every state that allows cancelling: the booked spots are given back.</summary>
    protected static void CancelBooking(Enrollment enrollment)
    {
        enrollment.Booking.RemoveStudent(enrollment.Student.Id);
        enrollment.TransitionTo(new CancelledState());
    }

    private EnrollmentException Forbidden(string action, Enrollment enrollment) =>
        new($"Cannot {action} the enrollment of {enrollment.Student.FullName} in '{enrollment.Booking.Name}': it is {Status}.");
}
