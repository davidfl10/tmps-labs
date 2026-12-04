using DanceSchool.App.Domain.States;
using DanceSchool.App.Infrastructure.Persistence;
using DanceSchool.App.Presentation;
using DanceSchool.App.Services.FrontDesk;
using DanceSchool.App.Services.Observers;

namespace DanceSchool.Tests;

/// <summary>Behavior changed at runtime by user input: typed lines become commands, plans and observer switches.</summary>
public class FrontDeskConsoleTests
{
    private readonly SchoolFixture _school = new();
    private readonly StringWriter _output = new();
    private readonly FrontDeskConsole _console;
    private readonly StudentNotifier _notifier;

    public FrontDeskConsoleTests()
    {
        _notifier = new StudentNotifier(_school.Notifications);
        _school.Events.Subscribe(_notifier);
        var catalog = new InMemoryCourseCatalog();
        var commands = new FrontDeskCommandFactory(_school.EnrollmentService, _school.AttendanceService, _school.Classes, catalog);

        _console = new FrontDeskConsole(new FrontDeskInvoker(), _school.Events, _output);
        _console.AddCommand("enroll", "", commands.Enroll);
        _console.AddCommand("pay", "", commands.Pay);
        _console.AddObserver("notify", _notifier);
    }

    [Fact]
    public void Typed_requests_are_executed_and_can_be_undone()
    {
        _console.Run(new StringReader("enroll 2 2 pass:2 +locker +extra:1\npay 2 2\nundo\nexit\n"));

        var enrollment = _school.Enrollments.Find(2, 2)!;
        Assert.Equal("2-class pass + locker + 1 extra class", enrollment.Subscription.Name);
        Assert.Equal(EnrollmentStatus.PendingPayment, enrollment.Status);
        Assert.Contains("Undone: payment", _output.ToString());
    }

    [Fact]
    public void Observers_are_switched_off_and_on_from_the_console()
    {
        _console.Run(new StringReader("enroll 2 2 monthly\noff notify\npay 2 2\n"));
        Assert.DoesNotContain(_school.Notifications.Sender.Sent, s => s.Message.Contains("is active"));

        _console.Handle("on notify");
        _school.Enrollments.Find(2, 2)!.Freeze();
        Assert.Contains(_school.Notifications.Sender.Sent, s => s.Message.Contains("is frozen"));
    }

    [Fact]
    public void Bad_input_is_reported_without_stopping_the_desk()
    {
        _console.Run(new StringReader("dance\nenroll 2 2 platinum\nenroll 2 2 pass:1\n"));

        Assert.Contains("Unknown request 'dance'", _output.ToString());
        Assert.Contains("Unknown plan 'platinum'", _output.ToString());
        Assert.NotNull(_school.Enrollments.Find(2, 2));
    }

    [Fact]
    public void Typed_class_counts_must_be_within_the_limit()
    {
        _console.Run(new StringReader("enroll 2 2 pass:2147483647 +extra:1\nenroll 2 2 pass:2 +extra:101\n"));

        Assert.Equal(2, _output.ToString().Split("needs a number from 1 to 100").Length - 1);
        Assert.Null(_school.Enrollments.Find(2, 2));
    }
}
