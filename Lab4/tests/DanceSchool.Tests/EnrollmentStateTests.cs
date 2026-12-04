using DanceSchool.App.Domain;
using DanceSchool.App.Domain.States;
using DanceSchool.App.Domain.Subscriptions;

namespace DanceSchool.Tests;

public class EnrollmentStateTests
{
    private readonly SchoolFixture _school = new();

    [Fact]
    public void Valid_transitions_move_through_the_lifecycle()
    {
        var enrollment = _school.EnrollIonInCourse();
        var visited = new List<EnrollmentStatus> { enrollment.Status };

        foreach (var action in new Action[] { enrollment.Pay, enrollment.Freeze, enrollment.Resume, enrollment.Cancel })
        {
            action();
            visited.Add(enrollment.Status);
        }

        Assert.Equal(
            [EnrollmentStatus.PendingPayment, EnrollmentStatus.Active, EnrollmentStatus.Frozen, EnrollmentStatus.Active, EnrollmentStatus.Cancelled],
            visited);
    }

    [Fact]
    public void Forbidden_actions_are_rejected_and_leave_the_state_unchanged()
    {
        var enrollment = _school.EnrollIonInCourse();

        Assert.Throws<EnrollmentException>(enrollment.CheckIn); // not paid yet
        Assert.Throws<EnrollmentException>(enrollment.Freeze);
        Assert.Equal(EnrollmentStatus.PendingPayment, enrollment.Status);

        enrollment.Pay();
        Assert.Throws<EnrollmentException>(enrollment.Pay); // paid twice
        enrollment.Freeze();
        Assert.Throws<EnrollmentException>(enrollment.CheckIn); // frozen
        Assert.Equal(0, enrollment.ClassesAttended);
    }

    [Fact]
    public void Last_class_of_the_plan_moves_the_enrollment_to_used_up()
    {
        var enrollment = _school.EnrollIonInCourse(new PerClassPass(2));
        enrollment.Pay();

        enrollment.CheckIn();
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        enrollment.CheckIn();
        Assert.Equal(EnrollmentStatus.UsedUp, enrollment.Status);
        Assert.Throws<EnrollmentException>(enrollment.CheckIn);

        enrollment.UndoCheckIn(); // a mistaken check-in can still be corrected
        Assert.Equal((EnrollmentStatus.Active, 1), (enrollment.Status, enrollment.ClassesAttended));
    }

    [Fact]
    public void Refund_is_only_possible_before_the_first_class()
    {
        var enrollment = _school.EnrollIonInCourse(new PerClassPass(4));
        enrollment.Pay();
        enrollment.CheckIn();

        Assert.Throws<EnrollmentException>(enrollment.RefundPayment);

        enrollment.UndoCheckIn();
        enrollment.RefundPayment();
        Assert.Equal(EnrollmentStatus.PendingPayment, enrollment.Status);
    }

    [Fact]
    public void Cancelled_is_final_and_gives_the_spots_back()
    {
        var enrollment = _school.EnrollIonInCourse();
        Assert.Equal(0, _school.Class(1).FreeSpots);

        enrollment.Cancel();

        Assert.Equal(1, _school.Class(1).FreeSpots);
        Assert.Throws<EnrollmentException>(enrollment.Pay);
        Assert.Throws<EnrollmentException>(enrollment.Cancel);
    }

    [Fact]
    public void A_frozen_enrollment_can_be_cancelled_and_gives_the_spots_back()
    {
        var enrollment = _school.EnrollIonInCourse();
        enrollment.Pay();
        enrollment.Freeze();

        enrollment.Cancel();

        Assert.Equal(EnrollmentStatus.Cancelled, enrollment.Status);
        Assert.Equal(1, _school.Class(1).FreeSpots);
    }
}
