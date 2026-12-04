using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;

namespace DanceSchool.App.Services;

/// <summary>
/// SRP: finds the enrollment a check-in belongs to. Whether the student may enter is decided by the enrollment's
/// state (State pattern), and who hears about it is decided by the subscribed observers.
/// </summary>
public class AttendanceService
{
    private readonly IEnrollmentRepository _enrollments;

    public AttendanceService(IEnrollmentRepository enrollments)
    {
        _enrollments = enrollments;
    }

    /// <exception cref="EnrollmentException">The student is not enrolled, or the enrollment's state forbids a check-in.</exception>
    public Enrollment CheckIn(int studentId, int classId)
    {
        var enrollment = FindEnrollment(studentId, classId);
        enrollment.CheckIn();
        return enrollment;
    }

    public Enrollment FindEnrollment(int studentId, int classId) =>
        _enrollments.Find(studentId, classId)
        ?? throw new EnrollmentException($"Student #{studentId} is not enrolled in class #{classId}.");
}
