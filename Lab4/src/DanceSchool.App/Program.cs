using System.Globalization;
using DanceSchool.App.Infrastructure.Notifications.MimeKitEmail;
using DanceSchool.App.Infrastructure.Notifications.Sms;
using DanceSchool.App.Infrastructure.Persistence;
using DanceSchool.App.Presentation;
using DanceSchool.App.Services;
using DanceSchool.App.Services.FrontDesk;
using DanceSchool.App.Services.Observers;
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
SeedData.PopulateSchedule(classes, SeedData.CreateClassTemplates(), weeks: 2); // Builder + Prototype (Lab 2)
SeedData.PopulateCourses(catalog, classes);                                      // Composite (Lab 3)

// Observer: one subject, observers subscribed here and switched on/off at runtime from the console.
var events = new EnrollmentEvents(output);
var audit = new AuditLog(output);
var revenue = new RevenueTracker(output);
var emailNotifier = new StudentNotifier(new MimeKitEmailNotificationFactory(outbox, output)); // Abstract Factory + Adapter
var smsNotifier = new StudentNotifier(new SmsNotificationFactory(output));
events.Subscribe(audit);
events.Subscribe(revenue);
events.Subscribe(smsNotifier);

var priceCalculator = new PriceCalculator([new StudentCardDiscount(), new LargePassDiscount()]);
var enrollmentService = new EnrollmentService(
    students, classes, enrollments, priceCalculator, new MimeKitEmailNotificationFactory(outbox, output), TimeProvider.System, events);
var attendanceService = new AttendanceService(enrollments);

// Command: the console builds commands, the invoker runs them and keeps the undo history.
var desk = new FrontDeskInvoker();
var console = new FrontDeskConsole(desk, events, output);
var commands = new FrontDeskCommandFactory(enrollmentService, attendanceService, classes, catalog);
console.AddCommand("enroll", "<student> <class id | course key> <plan> [add-ons]", commands.Enroll);
console.AddCommand("pay", "<student> <class id>", commands.Pay);
console.AddCommand("checkin", "<student> <class id>", commands.CheckIn);
console.AddCommand("freeze", "<student> <class id>", commands.Freeze);
console.AddCommand("resume", "<student> <class id>", commands.Resume);
console.AddCommand("cancel", "<student> <class id>  (final, cannot be undone)", commands.Cancel);
console.AddObserver("audit", audit);
console.AddObserver("revenue", revenue);
console.AddObserver("email", emailNotifier);
console.AddObserver("sms", smsNotifier);

Section("Classes and courses (Builder + Prototype from Lab 2, Composite from Lab 3)");
new CourseCatalogPrinter(catalog, output).Print();
output.WriteLine("  Students: 1 Ana Popescu (student card), 2 Ion Rusu, 3 Maria Ceban (student card), 4 Victor Lungu");
output.WriteLine($"  E-mails are saved as .eml files in {outbox}");

Section("1. Command + State + Observer: enroll, pay, check in");
Run("enroll 1 latin-mix pass:10 +locker",   // Composite booking with a decorated plan -> PendingPayment
    "enroll 4 latin-mix pass:2 +extra:2",
    "checkin 1 1",                          // State: a pending enrollment cannot check in
    "pay 1 1",                              // State: PendingPayment -> Active, observers react
    "pay 4 1",
    "pay 4 1",                              // State: an active enrollment cannot pay twice
    "checkin 4 1",
    "checkin 4 2");

Section("2. Undo: the receptionist takes back the latest mistakes");
Run("undo",                                 // the check-in at class 2 is taken back
    "enroll 2 hiphop-course monthly",
    "pay 2 3",
    "undo",                                 // the payment is refunded: Active -> PendingPayment
    "undo");                                // the booking is withdrawn and its spots are free again

Section("3. Observers switched at runtime: Victor asks for e-mails instead of SMS");
Run("off sms",
    "on email",
    "freeze 4 1",
    "checkin 4 2",                          // State: a frozen enrollment cannot check in
    "resume 4 1",
    "checkin 4 2",
    "checkin 4 4",
    "checkin 4 5",                          // the 4th class uses the plan up -> Active -> UsedUp
    "checkin 4 5");                         // State: UsedUp rejects check-ins

Section("4. A final command clears the undo history");
Run("cancel 1 1",
    "undo",
    "history");

Section("5. Schedule");
new ScheduleReportPrinter(classes, enrollments, output).Print();
output.WriteLine($"  Revenue collected: {revenue.Collected:0.00} MDL, audit entries: {audit.Entries.Count}");

Section("6. Your turn at the front desk (type 'help', 'exit' to leave)");
console.Run(Console.In);
output.WriteLine();

void Run(params string[] lines)
{
    foreach (var line in lines)
        console.Handle(line, echo: true);
}

void Section(string title)
{
    output.WriteLine();
    output.WriteLine($"=== {title} ===");
}
