using System.Globalization;
using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Schedule;
using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Domain.Subscriptions.AddOns;
using DanceSchool.App.Infrastructure.Notifications.MimeKitEmail;
using DanceSchool.App.Infrastructure.Notifications.Sms;
using DanceSchool.App.Infrastructure.Persistence;
using DanceSchool.App.Presentation;
using DanceSchool.App.Services;
using DanceSchool.App.Services.Pricing;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var output = Console.Out;
var outbox = Path.Combine(AppContext.BaseDirectory, "outbox");

// Composition root: the only place that knows the concrete classes (DIP).
var students = new InMemoryStudentRepository();
var classes = new InMemoryDanceClassRepository();
var enrollments = new InMemoryEnrollmentRepository();
var catalog = new InMemoryCourseCatalog();
SeedData.PopulateStudents(students);

var priceCalculator = new PriceCalculator([new StudentCardDiscount(), new LargePassDiscount()]);
// Abstract Factory (Lab 2) creates the Adapter (Lab 3): e-mails are real MIME messages built by MimeKit.
var enrollmentService = new EnrollmentService(
    students, classes, enrollments, priceCalculator, new MimeKitEmailNotificationFactory(outbox, output), TimeProvider.System);
var attendanceService = new AttendanceService(enrollments, new SmsNotificationFactory(output));

Section("1. Builder + Prototype (Lab 2): 2 weeks of classes cloned from the templates");
SeedData.PopulateSchedule(classes, SeedData.CreateClassTemplates(), weeks: 2);
foreach (var danceClass in classes.GetAll())
    output.WriteLine($"  #{danceClass.Id}  {danceClass.StartsAt:ddd dd MMM HH:mm}  {danceClass.Name,-16} capacity {danceClass.Capacity}");

Section("2. Composite: courses made of classes, and a program made of courses");
SeedData.PopulateCourses(catalog, classes);
new CourseCatalogPrinter(catalog, output).Print();

Section("3. Decorator: add-ons stacked around a plan at runtime");
ISubscription plan = new PerClassPass(10);
ShowPlan(plan);
plan = new LockerAddOn(plan);
ShowPlan(plan);
plan = new ShoeRentalAddOn(plan);
ShowPlan(plan);
ShowPlan(new ExtraClassesAddOn(new PerClassPass(2), classes: 2));

Section("4. All together: book a Composite with a decorated plan, confirmed through the MimeKit Adapter");
output.WriteLine($"  (e-mails are saved as .eml files in {outbox})");
var latinMix = catalog.Find(SeedData.LatinMix)!;
var hipHop = catalog.Find(SeedData.HipHopCourse)!;
TryEnroll(1, latinMix, new LockerAddOn(new PerClassPass(10)));                  // card + 10+ classes discounts
TryEnroll(2, classes.GetById(4)!, new ShoeRentalAddOn(new MonthlySubscription())); // a single class is a component too
TryEnroll(3, hipHop, new UnlimitedSubscription());
TryEnroll(4, latinMix, new PerClassPass(2));                                    // 2 classes cannot cover 4
TryEnroll(4, latinMix, new ExtraClassesAddOn(new PerClassPass(2), classes: 2)); // the add-on makes it 4
TryEnroll(2, hipHop, new MonthlySubscription());

Section("5. Composite booking is all or nothing");
TryEnroll(1, hipHop, new PerClassPass(4)); // both hip-hop classes are full
var salsaFirstWeek = classes.GetById(1)!;
output.WriteLine($"  Before: '{salsaFirstWeek.Name}' on {salsaFirstWeek.StartsAt:dd MMM} has {salsaFirstWeek.FreeSpots} free spots");
TryEnroll(2, latinMix, new PerClassPass(4)); // Ion is in the 26 Oct salsa class already -> the 19 Oct spot is released
output.WriteLine($"  After:  '{salsaFirstWeek.Name}' on {salsaFirstWeek.StartsAt:dd MMM} has {salsaFirstWeek.FreeSpots} free spots (rolled back)");

Section("6. Check-ins (SMS family): Victor's 2-class pass + 2 extra classes");
foreach (var classId in new[] { 1, 2, 4, 5, 5 })
{
    var allowed = attendanceService.CheckIn(4, classId);
    output.WriteLine($"  Check-in at class #{classId} for Victor Lungu: {(allowed ? "welcome!" : "denied")}");
}

Section("7. Schedule");
new ScheduleReportPrinter(classes, enrollments, output).Print();

// Keep the window open when started from the IDE or by double-click; skipped when input is redirected.
if (!Console.IsInputRedirected)
{
    output.WriteLine();
    output.WriteLine("Press any key to exit...");
    Console.ReadKey(intercept: true);
}

void ShowPlan(ISubscription subscription) =>
    output.WriteLine(
        $"  {subscription.Name,-52} base {subscription.BasePrice,7:0.00} MDL  " +
        $"classes {subscription.IncludedClasses?.ToString() ?? "unlimited",3}  " +
        $"Ana pays {priceCalculator.Calculate(students.GetById(1)!, subscription),7:0.00} MDL");

void TryEnroll(int studentId, IScheduleComponent booking, ISubscription subscription)
{
    try
    {
        var enrollment = enrollmentService.Enroll(studentId, booking, subscription);
        output.WriteLine($"  OK    {enrollment.Student.FullName} -> {enrollment.Booking.Name} ({Plural(enrollment.Booking.ClassCount, "class")})");
    }
    catch (EnrollmentException ex)
    {
        output.WriteLine($"  ERROR {ex.Message}");
    }
}

static string Plural(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}es";

void Section(string title)
{
    output.WriteLine();
    output.WriteLine($"=== {title} ===");
}
