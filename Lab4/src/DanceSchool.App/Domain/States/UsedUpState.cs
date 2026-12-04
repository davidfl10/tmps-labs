namespace DanceSchool.App.Domain.States;

/// <summary>Every class of the plan was attended. Only a mistaken last check-in can still be corrected.</summary>
public class UsedUpState : EnrollmentState
{
    public override EnrollmentStatus Status => EnrollmentStatus.UsedUp;

    public override void UndoCheckIn(Enrollment enrollment)
    {
        enrollment.RemoveAttendance();
        enrollment.TransitionTo(new ActiveState());
    }
}
