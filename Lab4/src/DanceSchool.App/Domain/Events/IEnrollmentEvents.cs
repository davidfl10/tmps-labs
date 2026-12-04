namespace DanceSchool.App.Domain.Events;

/// <summary>
/// Observer - Subject: enrollments report every state change here, and it is passed on to the observers
/// that are subscribed at that moment. Observers can subscribe and unsubscribe while the application runs.
/// </summary>
public interface IEnrollmentEvents
{
    void Subscribe(IEnrollmentObserver observer);
    void Unsubscribe(IEnrollmentObserver observer);
    void Publish(EnrollmentStatusChange change);
}
