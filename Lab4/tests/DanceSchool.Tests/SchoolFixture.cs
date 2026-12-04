using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Schedule;
using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Infrastructure.Persistence;
using DanceSchool.App.Services;
using DanceSchool.App.Services.Observers;
using DanceSchool.App.Services.Pricing;

namespace DanceSchool.Tests;

/// <summary>A small school wired like the composition root, with test doubles for the notifications.</summary>
public class SchoolFixture
{
    public static readonly Instructor Elena = new(1, "Elena", "Moraru", DanceStyle.Salsa);

    public InMemoryStudentRepository Students { get; } = new();
    public InMemoryDanceClassRepository Classes { get; } = new();
    public InMemoryEnrollmentRepository Enrollments { get; } = new();
    public FakeNotificationFactory Notifications { get; } = new();
    public EnrollmentEvents Events { get; }
    public EnrollmentService EnrollmentService { get; }
    public AttendanceService AttendanceService { get; }

    public SchoolFixture(EnrollmentEvents? events = null)
    {
        Events = events ?? new EnrollmentEvents();
        Students.Add(new Student(1, "Ana", "Popescu", "ana@mail.md", "+373 1", HasStudentCard: true));
        Students.Add(new Student(2, "Ion", "Rusu", "ion@mail.md", "+373 2"));
        Classes.Add(new DanceClass(1, "Salsa", DanceStyle.Salsa, Elena, new DateTime(2026, 10, 19, 18, 0, 0), capacity: 1));
        Classes.Add(new DanceClass(2, "Salsa", DanceStyle.Salsa, Elena, new DateTime(2026, 10, 26, 18, 0, 0), capacity: 5));

        EnrollmentService = new EnrollmentService(Students, Classes, Enrollments, new PriceCalculator([new StudentCardDiscount()]),
            Notifications, TimeProvider.System, Events);
        AttendanceService = new AttendanceService(Enrollments);
    }

    public DanceClass Class(int id) => Classes.GetById(id)!;

    /// <summary>Ion (no discount) books both salsa classes as one course.</summary>
    public Enrollment EnrollIonInCourse(ISubscription? subscription = null) =>
        EnrollmentService.Enroll(2, new Course("Salsa - 2 weeks", Class(1), Class(2)), subscription ?? new PerClassPass(2));
}
