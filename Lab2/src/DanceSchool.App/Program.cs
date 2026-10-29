using System.Globalization;
using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Builders;
using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Infrastructure.Notifications.Email;
using DanceSchool.App.Infrastructure.Notifications.Sms;
using DanceSchool.App.Infrastructure.Persistence;
using DanceSchool.App.Presentation;
using DanceSchool.App.Services;
using DanceSchool.App.Services.Pricing;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var output = Console.Out;

// Composition root: the only place that knows the concrete classes (DIP).
var students = new InMemoryStudentRepository();
var classes = new InMemoryDanceClassRepository();
var enrollments = new InMemoryEnrollmentRepository();
SeedData.PopulateStudents(students);

var priceCalculator = new PriceCalculator([new StudentCardDiscount(), new LargePassDiscount()]);
// Abstract Factory: each service receives a whole notification family (sender + matching formatter).
var enrollmentService = new EnrollmentService(
    students, classes, enrollments, priceCalculator, new EmailNotificationFactory(output), TimeProvider.System);
var attendanceService = new AttendanceService(enrollments, new SmsNotificationFactory(output));
var report = new ScheduleReportPrinter(classes, enrollments, output);

Section("1. Builder (a class assembled step by step, defaults for the rest)");
var balletKids = new DanceClassBuilder()
    .Named("Ballet Kids")
    .TaughtBy(new Instructor(3, "Irina", "Botnari", DanceStyle.Ballet))
    .StartingAt(new DateTime(2026, 10, 24, 10, 0, 0))
    .Build();
output.WriteLine($"  OK    {balletKids.Name}: style {balletKids.Style}, {balletKids.StartsAt:ddd HH:mm}, capacity {balletKids.Capacity}");
try
{
    new DanceClassBuilder().Named("Contemporary Flow").WithCapacity(6).Build();
}
catch (InvalidOperationException ex)
{
    output.WriteLine($"  ERROR {ex.Message}");
}

Section("2. Prototype (2 weeks of classes cloned from the templates)");
SeedData.PopulateSchedule(classes, SeedData.CreateClassTemplates(), weeks: 2);
foreach (var danceClass in classes.GetAll())
    output.WriteLine($"  #{danceClass.Id}  {danceClass.StartsAt:ddd dd MMM HH:mm}  {danceClass.Name,-16} capacity {danceClass.Capacity}");

Section("3. Enrollments (e-mail notification family)");
TryEnroll(1, 1, new PerClassPass(10));        // student card + large pass discounts
TryEnroll(2, 1, new MonthlySubscription());   // no discount
TryEnroll(3, 2, new UnlimitedSubscription()); // student card discount
TryEnroll(4, 2, new PerClassPass(2));
TryEnroll(1, 3, new PerClassPass(4));
TryEnroll(2, 3, new MonthlySubscription());

Section("4. Business rules");
TryEnroll(3, 3, new PerClassPass(4)); // class is full
TryEnroll(3, 6, new PerClassPass(4)); // next week's Hip-Hop is a separate clone with its own roster
TryEnroll(2, 1, new PerClassPass(4)); // already enrolled
TryEnroll(9, 1, new PerClassPass(4)); // unknown student

Section("5. Check-ins (SMS notification family; Victor has a 2-class pass)");
for (var i = 1; i <= 3; i++)
{
    var allowed = attendanceService.CheckIn(4, 2);
    output.WriteLine($"  Check-in #{i} for Victor Lungu: {(allowed ? "welcome!" : "denied")}");
}
attendanceService.CheckIn(1, 1);
attendanceService.CheckIn(3, 2);

Section("6. Schedule");
report.Print();

// Keep the window open when started from the IDE or by double-click; skipped when input is redirected.
if (!Console.IsInputRedirected)
{
    output.WriteLine();
    output.WriteLine("Press any key to exit...");
    Console.ReadKey(intercept: true);
}

void TryEnroll(int studentId, int classId, ISubscription subscription)
{
    try
    {
        var enrollment = enrollmentService.Enroll(studentId, classId, subscription);
        output.WriteLine($"  OK    {enrollment.Student.FullName} -> {enrollment.DanceClass.Name} ({enrollment.DanceClass.StartsAt:dd MMM})");
    }
    catch (EnrollmentException ex)
    {
        output.WriteLine($"  ERROR {ex.Message}");
    }
}

void Section(string title)
{
    output.WriteLine();
    output.WriteLine($"=== {title} ===");
}
