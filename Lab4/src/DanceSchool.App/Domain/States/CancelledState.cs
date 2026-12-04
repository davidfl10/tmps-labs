namespace DanceSchool.App.Domain.States;

/// <summary>Final state: every action is rejected by the base class.</summary>
public class CancelledState : EnrollmentState
{
    public override EnrollmentStatus Status => EnrollmentStatus.Cancelled;
}
