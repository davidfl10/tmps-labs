namespace DanceSchool.App.Domain.States;

/// <summary>Paused (holiday, injury): no check-ins until resumed, the unused classes are kept.</summary>
public class FrozenState : EnrollmentState
{
    public override EnrollmentStatus Status => EnrollmentStatus.Frozen;

    public override void Resume(Enrollment enrollment) => enrollment.TransitionTo(new ActiveState());
    public override void Cancel(Enrollment enrollment) => CancelBooking(enrollment);
}
