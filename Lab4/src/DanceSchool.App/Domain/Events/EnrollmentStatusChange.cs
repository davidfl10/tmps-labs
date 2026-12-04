using DanceSchool.App.Domain.States;

namespace DanceSchool.App.Domain.Events;

public record EnrollmentStatusChange(Enrollment Enrollment, EnrollmentStatus From, EnrollmentStatus To);
