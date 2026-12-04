using DanceSchool.App.Domain.Events;

namespace DanceSchool.App.Services.Observers;

/// <summary>Concrete observer: keeps a trail of every transition for the school administration.</summary>
public class AuditLog : IEnrollmentObserver
{
    private readonly List<string> _entries = [];
    private readonly TextWriter _output;

    public AuditLog(TextWriter output)
    {
        _output = output;
    }

    public IReadOnlyList<string> Entries => _entries;

    public void OnStatusChanged(EnrollmentStatusChange change)
    {
        var entry = $"{change.Enrollment.Student.FullName} / {change.Enrollment.Booking.Name}: {change.From} -> {change.To}";
        _entries.Add(entry);
        _output.WriteLine($"    [AUDIT] {entry}");
    }
}
