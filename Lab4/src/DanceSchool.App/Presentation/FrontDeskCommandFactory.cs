using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Schedule;
using DanceSchool.App.Services;
using DanceSchool.App.Services.FrontDesk;
using DanceSchool.App.Services.FrontDesk.Commands;

namespace DanceSchool.App.Presentation;

/// <summary>Command client: turns the arguments of a typed line into a command bound to its receiver.</summary>
public class FrontDeskCommandFactory
{
    private readonly EnrollmentService _enrollmentService;
    private readonly AttendanceService _attendanceService;
    private readonly IDanceClassRepository _classes;
    private readonly ICourseCatalog _catalog;

    public FrontDeskCommandFactory(
        EnrollmentService enrollmentService, AttendanceService attendanceService,
        IDanceClassRepository classes, ICourseCatalog catalog)
    {
        _enrollmentService = enrollmentService;
        _attendanceService = attendanceService;
        _classes = classes;
        _catalog = catalog;
    }

    /// <summary><c>&lt;student&gt; &lt;class id | course key&gt; &lt;plan&gt; [add-ons]</c></summary>
    public ICommand Enroll(string[] args)
    {
        if (args.Length < 3)
            throw new ArgumentException("Use: enroll <student> <class id | course key> <plan> [add-ons]");

        return new EnrollCommand(_enrollmentService, Number(args[0], "student"), Booking(args[1]), SubscriptionParser.Parse(args[2..]));
    }

    public ICommand Pay(string[] args) => new PayCommand(Enrollment(args));
    public ICommand CheckIn(string[] args) => new CheckInCommand(_attendanceService, Number(At(args, 0), "student"), Number(At(args, 1), "class"));
    public ICommand Freeze(string[] args) => new FreezeCommand(Enrollment(args));
    public ICommand Resume(string[] args) => new ResumeCommand(Enrollment(args));
    public ICommand Cancel(string[] args) => new CancelCommand(Enrollment(args));

    private IScheduleComponent Booking(string idOrKey) =>
        (int.TryParse(idOrKey, out var classId) ? _classes.GetById(classId) : _catalog.Find(idOrKey))
        ?? throw new ArgumentException($"There is no class or course '{idOrKey}'.");

    private Enrollment Enrollment(string[] args) =>
        _attendanceService.FindEnrollment(Number(At(args, 0), "student"), Number(At(args, 1), "class"));

    private static string At(string[] args, int index) =>
        index < args.Length ? args[index] : throw new ArgumentException("Use: <verb> <student> <class id>");

    private static int Number(string text, string what) =>
        int.TryParse(text, out var number) ? number : throw new ArgumentException($"The {what} must be a number, not '{text}'.");
}
