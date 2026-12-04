using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;

namespace DanceSchool.App.Services;

/// <summary>SRP: handles check-ins only. Abstract Factory client, like <see cref="EnrollmentService"/>.</summary>
public class AttendanceService
{
    private readonly IEnrollmentRepository _enrollments;
    private readonly INotificationSender _notifier;
    private readonly IMessageFormatter _messages;

    public AttendanceService(IEnrollmentRepository enrollments, INotificationFactory notifications)
    {
        _enrollments = enrollments;
        _notifier = notifications.CreateSender();
        _messages = notifications.CreateFormatter();
    }

    /// <returns><c>true</c> if the student was let in, <c>false</c> if the subscription is used up.</returns>
    public bool CheckIn(int studentId, int classId)
    {
        var enrollment = _enrollments.Find(studentId, classId)
            ?? throw new EnrollmentException($"Student #{studentId} is not enrolled in class #{classId}.");

        if (!enrollment.CanAttendNextClass)
        {
            _notifier.Send(enrollment.Student, _messages.SubscriptionUsedUp(enrollment));
            return false;
        }

        enrollment.RegisterAttendance();
        return true;
    }
}
