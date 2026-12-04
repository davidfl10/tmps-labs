using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Schedule;
using DanceSchool.App.Domain.Subscriptions;

namespace DanceSchool.App.Services;

/// <summary>
/// SRP: coordinates the enrollment use case only.
/// DIP: depends on abstractions; the concrete storage and notification channel are injected.
/// Abstract Factory client: takes the sender and its matching formatter from one <see cref="INotificationFactory"/>.
/// Pattern interaction: books an <see cref="IScheduleComponent"/> (Composite) with an <see cref="ISubscription"/>
/// that may be wrapped in add-ons (Decorator), and confirms through a sender that may be an Adapter.
/// </summary>
public class EnrollmentService
{
    private readonly IStudentRepository _students;
    private readonly IDanceClassRepository _classes;
    private readonly IEnrollmentRepository _enrollments;
    private readonly IPriceCalculator _priceCalculator;
    private readonly INotificationSender _notifier;
    private readonly IMessageFormatter _messages;
    private readonly TimeProvider _timeProvider;

    public EnrollmentService(
        IStudentRepository students,
        IDanceClassRepository classes,
        IEnrollmentRepository enrollments,
        IPriceCalculator priceCalculator,
        INotificationFactory notifications,
        TimeProvider timeProvider)
    {
        _students = students;
        _classes = classes;
        _enrollments = enrollments;
        _priceCalculator = priceCalculator;
        _notifier = notifications.CreateSender();
        _messages = notifications.CreateFormatter();
        _timeProvider = timeProvider;
    }

    /// <summary>Books a single class by its id.</summary>
    public Enrollment Enroll(int studentId, int classId, ISubscription subscription)
    {
        var danceClass = _classes.GetById(classId)
            ?? throw new EnrollmentException($"Class #{classId} does not exist.");

        return Enroll(studentId, danceClass, subscription);
    }

    /// <summary>Books a single class or a whole course: both are an <see cref="IScheduleComponent"/>.</summary>
    public Enrollment Enroll(int studentId, IScheduleComponent booking, ISubscription subscription)
    {
        var student = _students.GetById(studentId)
            ?? throw new EnrollmentException($"Student #{studentId} does not exist.");

        if (!subscription.CanAttend(booking.ClassCount - 1))
            throw new EnrollmentException(
                $"A {subscription.Name} does not cover the {booking.ClassCount} classes of '{booking.Name}'.");

        booking.AddStudent(student.Id); // a course books all its classes, or none of them

        var price = _priceCalculator.Calculate(student, subscription);
        var enrollment = new Enrollment(student, booking, subscription, price, _timeProvider.GetLocalNow().DateTime);
        _enrollments.Add(enrollment);

        _notifier.Send(student, _messages.EnrollmentConfirmed(enrollment));

        return enrollment;
    }
}
