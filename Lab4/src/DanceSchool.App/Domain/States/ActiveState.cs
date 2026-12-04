namespace DanceSchool.App.Domain.States;

/// <summary>Paid: the student can attend until the plan is used up.</summary>
public class ActiveState : EnrollmentState
{
    public override EnrollmentStatus Status => EnrollmentStatus.Active;

    public override void CheckIn(Enrollment enrollment)
    {
        enrollment.AddAttendance();
        if (!enrollment.Subscription.CanAttend(enrollment.ClassesAttended))
            enrollment.TransitionTo(new UsedUpState());
    }

    public override void UndoCheckIn(Enrollment enrollment) => enrollment.RemoveAttendance();

    /// <summary>Money back only before the first class.</summary>
    public override void RefundPayment(Enrollment enrollment)
    {
        if (enrollment.ClassesAttended > 0)
            throw new EnrollmentException(
                $"Cannot refund {enrollment.Student.FullName}: {enrollment.ClassesAttended} class(es) already attended.");

        enrollment.TransitionTo(new PendingPaymentState());
    }

    public override void Freeze(Enrollment enrollment) => enrollment.TransitionTo(new FrozenState());
    public override void Cancel(Enrollment enrollment) => CancelBooking(enrollment);
}
