using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Schedule;
using DanceSchool.App.Domain.States;
using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Domain.Subscriptions.AddOns;

namespace DanceSchool.Tests;

public class EnrollmentServiceTests
{
    private readonly SchoolFixture _school = new();

    [Fact]
    public void Enroll_saves_a_pending_enrollment_with_discounted_price_and_notifies_student()
    {
        var enrollment = _school.EnrollmentService.Enroll(1, 1, new MonthlySubscription());

        Assert.Equal(510m, enrollment.FinalPrice);
        Assert.Equal(EnrollmentStatus.PendingPayment, enrollment.Status);
        Assert.Same(enrollment, _school.Enrollments.Find(1, 1));
        var (recipient, message) = Assert.Single(_school.Notifications.Sender.Sent);
        Assert.Equal(1, recipient.Id);
        Assert.Contains("510.00 MDL", message);
    }

    [Fact]
    public void Enroll_fails_when_class_is_full()
    {
        _school.EnrollmentService.Enroll(1, 1, new MonthlySubscription());

        var ex = Assert.Throws<EnrollmentException>(() => _school.EnrollmentService.Enroll(2, 1, new MonthlySubscription()));
        Assert.Contains("full", ex.Message);
        Assert.Single(_school.Notifications.Sender.Sent); // only the first student was notified
    }

    [Fact]
    public void Enroll_fails_for_unknown_student()
    {
        Assert.Throws<EnrollmentException>(() => _school.EnrollmentService.Enroll(99, 1, new MonthlySubscription()));
        Assert.Empty(_school.Notifications.Sender.Sent);
    }

    [Fact]
    public void Course_booking_is_found_through_any_of_its_classes()
    {
        var enrollment = _school.EnrollIonInCourse();

        Assert.Same(enrollment, _school.Enrollments.Find(2, 1));
        Assert.Same(enrollment, _school.Enrollments.Find(2, 2));
    }

    [Fact]
    public void Plan_must_cover_every_class_of_the_booking_add_ons_included()
    {
        var course = new Course("Salsa - 2 weeks", _school.Class(1), _school.Class(2));

        Assert.Throws<EnrollmentException>(() => _school.EnrollmentService.Enroll(2, course, new PerClassPass(1)));
        Assert.Equal(1, _school.Class(1).FreeSpots); // a rejected plan books nothing
        _school.EnrollmentService.Enroll(2, course, new ExtraClassesAddOn(new PerClassPass(1), classes: 1));
    }

    [Fact]
    public void Withdraw_cancels_the_booking_and_deletes_the_record()
    {
        var enrollment = _school.EnrollIonInCourse();

        _school.EnrollmentService.Withdraw(enrollment);

        Assert.Equal(EnrollmentStatus.Cancelled, enrollment.Status);
        Assert.Null(_school.Enrollments.Find(2, 1));
        Assert.Equal(1, _school.Class(1).FreeSpots);
    }
}
