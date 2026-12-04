namespace DanceSchool.App.Domain.States;

/// <summary>
/// State - State interface: every front-desk action on an <see cref="Enrollment"/> is answered by its current state,
/// which either does the work and moves the enrollment to the next state, or rejects the action.
/// </summary>
public interface IEnrollmentState
{
    EnrollmentStatus Status { get; }

    void Pay(Enrollment enrollment);
    void RefundPayment(Enrollment enrollment);
    void CheckIn(Enrollment enrollment);
    void UndoCheckIn(Enrollment enrollment);
    void Freeze(Enrollment enrollment);
    void Resume(Enrollment enrollment);
    void Cancel(Enrollment enrollment);
}
