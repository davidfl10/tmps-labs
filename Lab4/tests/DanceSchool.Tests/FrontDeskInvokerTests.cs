using DanceSchool.App.Domain;
using DanceSchool.App.Domain.States;
using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Services.FrontDesk;
using DanceSchool.App.Services.FrontDesk.Commands;

namespace DanceSchool.Tests;

public class FrontDeskInvokerTests
{
    private readonly SchoolFixture _school = new();
    private readonly FrontDeskInvoker _desk = new();

    private Enrollment EnrollThroughDesk()
    {
        _desk.Execute(new EnrollCommand(_school.EnrollmentService, 2, _school.Class(2), new PerClassPass(4)));
        return _school.Enrollments.Find(2, 2)!;
    }

    [Fact]
    public void Executing_and_undoing_a_command_restores_the_original_state()
    {
        var enrollment = EnrollThroughDesk();
        _desk.Execute(new PayCommand(enrollment));
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);

        _desk.Undo();

        Assert.Equal(EnrollmentStatus.PendingPayment, enrollment.Status);
    }

    [Fact]
    public void Freeze_and_resume_undo_each_other()
    {
        var enrollment = EnrollThroughDesk();
        _desk.Execute(new PayCommand(enrollment));

        _desk.Execute(new FreezeCommand(enrollment));
        _desk.Execute(new ResumeCommand(enrollment));
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);

        _desk.Undo(); // undo resume -> frozen again
        Assert.Equal(EnrollmentStatus.Frozen, enrollment.Status);
        _desk.Undo(); // undo freeze -> active again
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
    }

    [Fact]
    public void Commands_are_undone_in_reverse_order()
    {
        var enrollment = EnrollThroughDesk();
        _desk.Execute(new PayCommand(enrollment));
        _desk.Execute(new CheckInCommand(_school.AttendanceService, 2, 2));
        Assert.Equal((4, 1), (_school.Class(2).FreeSpots, enrollment.ClassesAttended));

        Assert.Contains("check-in", _desk.Undo());
        Assert.Contains("payment", _desk.Undo());
        Assert.Contains("enroll", _desk.Undo());

        Assert.Equal((5, 0), (_school.Class(2).FreeSpots, enrollment.ClassesAttended)); // the spot is free again
        Assert.Null(_school.Enrollments.Find(2, 2));
        Assert.Null(_desk.Undo());
    }

    [Fact]
    public void A_failed_command_is_not_recorded()
    {
        var enrollment = EnrollThroughDesk();

        Assert.Throws<EnrollmentException>(() => _desk.Execute(new CheckInCommand(_school.AttendanceService, 2, 2))); // not paid
        Assert.Single(_desk.History);
        Assert.Contains("enroll", _desk.Undo());
        Assert.Equal(EnrollmentStatus.Cancelled, enrollment.Status);
    }

    [Fact]
    public void A_final_command_clears_the_undo_history()
    {
        var enrollment = EnrollThroughDesk();

        _desk.Execute(new CancelCommand(enrollment));

        Assert.False(_desk.CanUndo);
        Assert.Equal(2, _desk.History.Count);
    }
}
