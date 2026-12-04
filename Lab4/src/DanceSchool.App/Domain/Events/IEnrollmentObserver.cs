namespace DanceSchool.App.Domain.Events;

/// <summary>
/// Observer - Observer interface: anything that reacts when an enrollment changes its state.
/// Observers only react (send, log, count); they must not change enrollments, so a notification never starts a loop.
/// </summary>
public interface IEnrollmentObserver
{
    void OnStatusChanged(EnrollmentStatusChange change);
}
