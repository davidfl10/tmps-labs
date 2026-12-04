namespace DanceSchool.App.Domain.States;

/// <summary>Booked but not paid yet: the spot is held, but the student cannot attend.</summary>
public class PendingPaymentState : EnrollmentState
{
    public override EnrollmentStatus Status => EnrollmentStatus.PendingPayment;

    public override void Pay(Enrollment enrollment) => enrollment.TransitionTo(new ActiveState());
    public override void Cancel(Enrollment enrollment) => CancelBooking(enrollment);
}
