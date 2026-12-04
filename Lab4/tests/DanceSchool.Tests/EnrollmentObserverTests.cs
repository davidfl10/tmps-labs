using DanceSchool.App.Domain.Events;
using DanceSchool.App.Domain.States;
using DanceSchool.App.Services.Observers;

namespace DanceSchool.Tests;

public class EnrollmentObserverTests
{
    private readonly SchoolFixture _school = new();

    private sealed class RecordingObserver : IEnrollmentObserver
    {
        public List<EnrollmentStatusChange> Changes { get; } = [];
        public void OnStatusChanged(EnrollmentStatusChange change) => Changes.Add(change);
    }

    [Fact]
    public void All_subscribed_observers_are_notified_unsubscribed_ones_are_not()
    {
        var first = new RecordingObserver();
        var second = new RecordingObserver();
        _school.Events.Subscribe(first);
        _school.Events.Subscribe(second);
        var enrollment = _school.EnrollIonInCourse();

        enrollment.Pay();
        _school.Events.Unsubscribe(second);
        enrollment.Freeze();

        Assert.Equal([EnrollmentStatus.Active, EnrollmentStatus.Frozen], first.Changes.Select(c => c.To));
        var only = Assert.Single(second.Changes);
        Assert.Equal((EnrollmentStatus.PendingPayment, EnrollmentStatus.Active), (only.From, only.To));
    }

    [Fact]
    public void Student_notifier_sends_the_new_status_through_its_channel()
    {
        _school.Events.Subscribe(new StudentNotifier(_school.Notifications));
        var enrollment = _school.EnrollIonInCourse();
        var sentBefore = _school.Notifications.Sender.Sent.Count; // the enrollment confirmation

        enrollment.Pay();

        var (recipient, message) = _school.Notifications.Sender.Sent[sentBefore];
        Assert.Equal("Ion", recipient.FirstName);
        Assert.Contains("is active", message);
    }

    [Fact]
    public void Audit_log_records_every_transition()
    {
        var audit = new AuditLog(TextWriter.Null);
        _school.Events.Subscribe(audit);
        var enrollment = _school.EnrollIonInCourse();

        enrollment.Pay();
        enrollment.Cancel();

        Assert.Equal(
            ["Ion Rusu / Salsa - 2 weeks: PendingPayment -> Active", "Ion Rusu / Salsa - 2 weeks: Active -> Cancelled"],
            audit.Entries);
    }

    private sealed class FailingObserver : IEnrollmentObserver
    {
        public void OnStatusChanged(EnrollmentStatusChange change) => throw new IOException("outbox is not writable");
    }

    [Fact]
    public void A_failing_observer_does_not_stop_the_others_or_the_state_change()
    {
        var errors = new StringWriter();
        var events = new EnrollmentEvents(errors);
        var after = new RecordingObserver();
        events.Subscribe(new FailingObserver());
        events.Subscribe(after);
        var enrollment = new SchoolFixture(events).EnrollIonInCourse();

        enrollment.Pay();

        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Single(after.Changes);
        Assert.Contains("outbox is not writable", errors.ToString());
    }

    [Fact]
    public void Revenue_tracker_counts_payments_and_refunds()
    {
        var revenue = new RevenueTracker(TextWriter.Null);
        _school.Events.Subscribe(revenue);
        var enrollment = _school.EnrollIonInCourse(); // 2-class pass: 180 MDL

        enrollment.Pay();
        Assert.Equal(180m, revenue.Collected);
        enrollment.RefundPayment();
        Assert.Equal(0m, revenue.Collected);
    }

    [Fact]
    public void An_observer_can_unsubscribe_while_being_notified()
    {
        var events = _school.Events;
        var late = new RecordingObserver();
        events.Subscribe(new OneShotObserver(events));
        events.Subscribe(late);
        var enrollment = _school.EnrollIonInCourse();

        enrollment.Pay();
        enrollment.Freeze();

        Assert.Equal(2, late.Changes.Count); // the loop was not broken by the unsubscribe
        Assert.Single(events.Observers);
    }

    private sealed class OneShotObserver(IEnrollmentEvents events) : IEnrollmentObserver
    {
        public void OnStatusChanged(EnrollmentStatusChange change) => events.Unsubscribe(this);
    }
}
