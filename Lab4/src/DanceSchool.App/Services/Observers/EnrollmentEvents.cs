using DanceSchool.App.Domain.Events;

namespace DanceSchool.App.Services.Observers;

/// <summary>Observer - concrete Subject. Knows its observers only through <see cref="IEnrollmentObserver"/>.</summary>
public class EnrollmentEvents : IEnrollmentEvents
{
    private readonly List<IEnrollmentObserver> _observers = [];
    private readonly TextWriter _errors;

    /// <param name="errors">Where a failing observer is reported. The state change has already happened, so an
    /// observer error must not undo it or keep the other observers from being notified.</param>
    public EnrollmentEvents(TextWriter? errors = null)
    {
        _errors = errors ?? TextWriter.Null;
    }

    public IReadOnlyList<IEnrollmentObserver> Observers => _observers;

    public void Subscribe(IEnrollmentObserver observer)
    {
        if (!_observers.Contains(observer))
            _observers.Add(observer);
    }

    public void Unsubscribe(IEnrollmentObserver observer) => _observers.Remove(observer);

    public void Publish(EnrollmentStatusChange change)
    {
        // A copy, so an observer may unsubscribe while being notified.
        foreach (var observer in _observers.ToArray())
        {
            try
            {
                observer.OnStatusChanged(change);
            }
            catch (Exception ex)
            {
                _errors.WriteLine($"    [WARN] {observer.GetType().Name} failed: {ex.Message}");
            }
        }
    }
}
