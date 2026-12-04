# Report — Structural Design Patterns

**Laboratory work no. 3** (task: *Laboratory Work No. 2 — Structural Design Patterns*) · Florea David, FAF-242

## 1. Domain description

The application manages a dance school. Instructors teach weekly group classes (salsa, bachata, hip-hop…) with a
limited number of spots. Students book either a **single class** or a **course**: a weekly series of classes, or a
program made of several courses (e.g. *Latin Mix* = 2 weeks of salsa + 2 weeks of bachata). They pay with a
**plan** (per-class pass, monthly, unlimited) that can be extended with **add-ons** (locker, shoe rental, extra
classes). Discounts are applied, the booking is confirmed by **e-mail**, and check-ins are counted against the plan.

Lab 1 introduced SOLID, Lab 2 added Builder (class templates), Prototype (weekly occurrences cloned from templates)
and Abstract Factory (notification channel families). This lab adds **Composite**, **Decorator** and **Adapter**.

**Pattern interaction.** A single call, `EnrollmentService.Enroll(studentId, booking, subscription)`, passes through
all three: it asks the booking (Composite) how many classes it has and books all of them, checks the decorated plan
(Decorator) covers them and prices it, and sends the confirmation through `INotificationSender`, which is the MimeKit
Adapter created by an Abstract Factory from Lab 2. The classes in the courses were created with the Builder and
Prototype from Lab 2.

---

## 2. Composite

**Problem.** In Lab 2 a student could only enroll in one `DanceClass`. The school also sells courses ("Salsa
Beginners - 2 weeks") and programs made of courses ("Latin Mix"). Without Composite, `EnrollmentService`, the
repository and the report would need separate code paths for classes, courses and programs, with type checks.

**Solution.** `IScheduleComponent` is what can be booked. `DanceClass` is the leaf; `Course` holds any components
(classes or other courses) and answers every question by delegating to its parts.

```mermaid
classDiagram
    direction TB
    class IScheduleComponent {
        <<interface>>
        +string Name
        +DateTime StartsAt
        +int ClassCount
        +int FreeSpots
        +IReadOnlyList~IScheduleComponent~ Children
        +Includes(int classId) bool
        +AddStudent(int studentId) void
        +RemoveStudent(int studentId) void
    }
    class DanceClass {
        <<Leaf>>
        -HashSet~int~ _enrolledStudentIds
        +int Id
        +int Capacity
        +ClassCount = 1
        +Children = empty
        +AddStudent(int) void
        +RemoveStudent(int) void
        +Clone() DanceClass
    }
    class Course {
        <<Composite>>
        -List~IScheduleComponent~ _children
        +Add(IScheduleComponent part) void
        +ClassCount = sum of parts
        +FreeSpots = min of parts
        +AddStudent(int) void  all or nothing
    }
    class EnrollmentService {
        <<Client>>
        +Enroll(int studentId, IScheduleComponent booking, ISubscription plan) Enrollment
    }
    class CourseCatalogPrinter {
        <<Client>>
        -Print(IScheduleComponent node, int depth) void
    }
    class Enrollment {
        +IScheduleComponent Booking
    }
    IScheduleComponent <|.. DanceClass
    IScheduleComponent <|.. Course
    Course o-- "1..*" IScheduleComponent : children
    EnrollmentService ..> IScheduleComponent
    CourseCatalogPrinter ..> IScheduleComponent
    Enrollment --> IScheduleComponent : booking
```

**Code** — [`Domain/Schedule/Course.cs`](src/DanceSchool.App/Domain/Schedule/Course.cs)

```csharp
public int ClassCount => _children.Sum(c => c.ClassCount);

/// <summary>A course can take only as many students as its fullest part.</summary>
public int FreeSpots => _children.Min(c => c.FreeSpots);

public bool Includes(int classId) => _children.Any(c => c.Includes(classId));

/// <summary>All or nothing: if one part rejects the student, the parts already booked are released again.</summary>
public void AddStudent(int studentId)
{
    var booked = new List<IScheduleComponent>();
    try
    {
        foreach (var child in _children)
        {
            child.AddStudent(studentId);
            booked.Add(child);
        }
    }
    catch
    {
        foreach (var child in booked)
            child.RemoveStudent(studentId);
        throw;
    }
}
```

Each member is answered by calling the same member on the children, whatever they are, so the recursion works at any
depth. The leaf has the same interface (`Children` is empty, `ClassCount` is 1), so clients such as
`EnrollmentService` and `CourseCatalogPrinter` never check whether they got a class or a course.

**Unit tests** — [`CourseCompositeTests.cs`](tests/DanceSchool.Tests/CourseCompositeTests.cs)

| Test | What it proves |
|---|---|
| `Leaf_and_course_are_used_through_the_same_interface` | one client method reads `ClassCount`, `FreeSpots`, `StartsAt` from a class and from a course |
| `Nested_courses_answer_by_delegating_to_all_their_parts` | a course of courses sums the classes, takes the minimum free spots and finds any nested class |
| `Adding_a_student_to_a_course_books_every_class` | booking the root books every leaf, also through a nested course |
| `Course_booking_is_all_or_nothing` | when one class is full, the spot already taken in the other class is released |
| `A_course_cannot_book_the_same_class_twice` | a class that is already part of a course (directly or through a sub-course) cannot be added again, so `ClassCount` never counts it twice |
| `A_course_cannot_contain_itself` | adding a parent into its own child is rejected (no infinite recursion) |
| `EnrollmentServiceTests.Course_booking_is_found_through_any_of_its_classes` | the service and the repository work with a course exactly like with a class |

---

## 3. Decorator

**Problem.** The school sells extras with a plan: a locker, dance shoe rental, extra classes at a lower price. Any
plan can be combined with any extras. With inheritance we would need a class per combination
(`TenClassPassWithLockerAndShoes`…), and every new extra would double their number.

**Solution.** Add-ons are decorators: each wraps an `ISubscription`, is an `ISubscription` itself, and forwards to
the wrapped object, adding its own part. They can be stacked at runtime in any order.

```mermaid
classDiagram
    direction TB
    class ISubscription {
        <<interface>>
        +string Name
        +decimal BasePrice
        +int? IncludedClasses
        +CanAttend(int classesAlreadyAttended) bool
    }
    class PerClassPass {
        <<ConcreteComponent>>
    }
    class MonthlySubscription {
        <<ConcreteComponent>>
    }
    class UnlimitedSubscription {
        <<ConcreteComponent>>
    }
    class SubscriptionAddOn {
        <<abstract Decorator>>
        #ISubscription Inner
        #string AddOnName*
        #decimal AddOnPrice*
        +Name = Inner.Name + AddOnName
        +BasePrice = Inner.BasePrice + AddOnPrice
        +IncludedClasses = Inner.IncludedClasses
        +CanAttend(int) bool
    }
    class LockerAddOn {
        <<ConcreteDecorator>>
    }
    class ShoeRentalAddOn {
        <<ConcreteDecorator>>
    }
    class ExtraClassesAddOn {
        <<ConcreteDecorator>>
        +int Classes
        +IncludedClasses = Inner + Classes
        +CanAttend(int) bool
    }
    class PriceCalculator {
        <<Client>>
        +Calculate(Student, ISubscription) decimal
    }
    ISubscription <|.. PerClassPass
    ISubscription <|.. MonthlySubscription
    ISubscription <|.. UnlimitedSubscription
    ISubscription <|.. SubscriptionAddOn
    SubscriptionAddOn o-- "1" ISubscription : wraps
    SubscriptionAddOn <|-- LockerAddOn
    SubscriptionAddOn <|-- ShoeRentalAddOn
    SubscriptionAddOn <|-- ExtraClassesAddOn
    PriceCalculator ..> ISubscription
```

**Code** — [`SubscriptionAddOn.cs`](src/DanceSchool.App/Domain/Subscriptions/AddOns/SubscriptionAddOn.cs),
[`ExtraClassesAddOn.cs`](src/DanceSchool.App/Domain/Subscriptions/AddOns/ExtraClassesAddOn.cs)

```csharp
public abstract class SubscriptionAddOn : ISubscription
{
    protected SubscriptionAddOn(ISubscription inner) => Inner = inner ?? throw new ArgumentNullException(nameof(inner));

    protected ISubscription Inner { get; }
    protected abstract string AddOnName { get; }
    protected abstract decimal AddOnPrice { get; }

    public string Name => $"{Inner.Name} + {AddOnName}";
    public decimal BasePrice => Inner.BasePrice + AddOnPrice;
    public virtual int? IncludedClasses => Inner.IncludedClasses;
    public virtual bool CanAttend(int classesAlreadyAttended) => Inner.CanAttend(classesAlreadyAttended);
}

public class ExtraClassesAddOn : SubscriptionAddOn
{
    public override int? IncludedClasses => Inner.IncludedClasses + Classes;

    // The first Classes attended classes are paid by this add-on, the rest by the wrapped plan.
    public override bool CanAttend(int classesAlreadyAttended) =>
        Inner.CanAttend(Math.Max(0, classesAlreadyAttended - Classes));
}
```

Every member first calls `Inner` and then adds its own part, so the result of a stack is built by passing through
every layer. `LockerAddOn` and `ShoeRentalAddOn` only add a price; `ExtraClassesAddOn` also changes behavior: a
2-class pass with 2 extra classes lets Victor attend 4 classes and book the 4-class *Latin Mix*.

**A problem we had to fix.** `LargePassDiscount` used to check `subscription is PerClassPass { Classes: >= 10 }`.
A decorated pass is a `LockerAddOn`, not a `PerClassPass`, so the discount silently disappeared. Two changes fixed it:
`SubscriptionAddOn.Plan` gives the plan at the center of the add-ons (the discount checks that it is a pass), and
`IncludedClasses` on `ISubscription` (forwarded by decorators) gives the class count of the whole decorated plan, so a
pass made large by extra classes is discounted too. A monthly plan with extra classes stays at full price.
This is a known cost of Decorator: a client that depends on the concrete type of the wrapped object must look inside.

**Unit tests** — [`SubscriptionAddOnTests.cs`](tests/DanceSchool.Tests/SubscriptionAddOnTests.cs)

| Test | What it proves |
|---|---|
| `Each_add_on_adds_its_price_and_name_to_the_wrapped_plan` | two stacked decorators add their prices and names; other members are forwarded unchanged |
| `Add_ons_can_be_stacked_in_any_order_with_the_same_result` | the same add-ons in two different orders give the same price, class limit and attendance rule |
| `Extra_classes_add_on_changes_how_many_classes_can_be_attended` | a decorator changes behavior (`CanAttend`), and an unlimited plan stays unlimited |
| `Discounts_still_apply_to_a_plan_wrapped_in_add_ons` | the pricing client works through decorators: (900 + 60) − 15 % − 10 % = 734.40 |
| `Large_plan_discount_applies_to_passes_only_even_when_extra_classes_make_a_plan_large` | an 8-class pass + 2 extra classes gets 10 % off (774 MDL); a monthly plan + 2 extra classes does not (740 MDL) |
| `EnrollmentServiceTests.Plan_must_cover_every_class_of_the_booking_add_ons_included` | a 2-class pass is rejected for a 3-class course, the same pass + 1 extra class is accepted |

---

## 4. Adapter

**Problem.** Until now e-mails were only simulated (`EmailNotificationSender` printed a line). Real e-mails need a
MIME message: encoded headers, addresses with display names, a body part with a charset. We use **MimeKit**, a
third-party NuGet library we cannot change. Its interface is incompatible with ours: our services call
`INotificationSender.Send(Student recipient, string message)`; MimeKit wants a `MimeMessage` built from
`MailboxAddress` objects, a `Subject` and a `TextPart` body, and writes it to a file or a stream.

**Solution.** `MimeKitEmailSender` implements our `INotificationSender` (target) and translates each call into
MimeKit's model (adaptee). The finished message is saved as a standard `.eml` file in an outbox folder (an SMTP
pickup directory from which a mail server delivers it). A new Abstract Factory family from Lab 2,
`MimeKitEmailNotificationFactory`, creates the adapter together with the e-mail formatter, so the services are
switched to real e-mail by changing one line in `Program.cs`.

```mermaid
classDiagram
    direction LR
    class INotificationSender {
        <<interface Target>>
        +Send(Student recipient, string message) void
    }
    class MimeKitEmailSender {
        <<Adapter>>
        -MailboxAddress _from
        -string _subject
        -string _outboxDirectory
        +Send(Student recipient, string message) void
    }
    class MimeMessage {
        <<Adaptee - MimeKit>>
        +InternetAddressList From
        +InternetAddressList To
        +string Subject
        +MimeEntity Body
        +WriteTo(string fileName) void
    }
    class MailboxAddress {
        <<Adaptee - MimeKit>>
        +MailboxAddress(string name, string address)
    }
    class TextPart {
        <<Adaptee - MimeKit>>
        +string Text
    }
    class INotificationFactory {
        <<interface>>
        +CreateSender() INotificationSender
        +CreateFormatter() IMessageFormatter
    }
    class MimeKitEmailNotificationFactory
    class EnrollmentService {
        <<Client>>
    }
    INotificationSender <|.. MimeKitEmailSender
    MimeKitEmailSender ..> MimeMessage : builds and writes
    MimeKitEmailSender ..> MailboxAddress
    MimeKitEmailSender ..> TextPart
    INotificationFactory <|.. MimeKitEmailNotificationFactory
    MimeKitEmailNotificationFactory ..> MimeKitEmailSender : creates
    EnrollmentService ..> INotificationFactory
    EnrollmentService ..> INotificationSender : Send
```

**Code** — [`Infrastructure/Notifications/MimeKitEmail/MimeKitEmailSender.cs`](src/DanceSchool.App/Infrastructure/Notifications/MimeKitEmail/MimeKitEmailSender.cs)

```csharp
internal sealed class MimeKitEmailSender : INotificationSender
{
    public void Send(Student recipient, string message)
    {
        // Translate our call (a Student and a plain string) into the library's model.
        var email = new MimeMessage();
        email.From.Add(_from);
        email.To.Add(new MailboxAddress(recipient.FullName, recipient.Email));
        email.Subject = _subject;
        email.Body = new TextPart("plain") { Text = message };

        Directory.CreateDirectory(_outboxDirectory);
        var fileName = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.eml";
        email.WriteTo(Path.Combine(_outboxDirectory, fileName));

        _log.WriteLine($"    [EMAIL via MimeKit -> {recipient.Email}] {message}");
    }
}
```

The adapter keeps our method signature and translates the data: our `Student` record becomes a `MailboxAddress`
with display name, our string becomes a `TextPart`, and the subject and sender, which our interface does not have,
are supplied by the adapter's configuration. No other class in the project references MimeKit.

**Unit tests** — [`MimeKitAdapterTests.cs`](tests/DanceSchool.Tests/MimeKitAdapterTests.cs)

| Test | What it proves |
|---|---|
| `Adapter_translates_our_call_into_a_mime_message` | the saved file, read back by MimeKit, has the student as `To` (name + address), the school as `From`, the subject and our text as body |
| `Every_call_produces_a_separate_email` | each `Send` is one message, also for different addresses |
| `Enrollment_service_sends_through_the_adapter_without_knowing_it` | the unchanged `EnrollmentService` produces a real e-mail with the price when given the MimeKit factory |

---

## 5. Test log

```
$ dotnet test --logger "console;verbosity=normal"
  Passed DanceSchool.Tests.CourseCompositeTests.Leaf_and_course_are_used_through_the_same_interface [2 ms]
  Passed DanceSchool.Tests.CourseCompositeTests.Nested_courses_answer_by_delegating_to_all_their_parts [< 1 ms]
  Passed DanceSchool.Tests.CourseCompositeTests.Adding_a_student_to_a_course_books_every_class [< 1 ms]
  Passed DanceSchool.Tests.CourseCompositeTests.Course_booking_is_all_or_nothing [3 ms]
  Passed DanceSchool.Tests.CourseCompositeTests.A_course_cannot_book_the_same_class_twice [< 1 ms]
  Passed DanceSchool.Tests.CourseCompositeTests.A_course_cannot_contain_itself [< 1 ms]
  Passed DanceSchool.Tests.SubscriptionAddOnTests.Each_add_on_adds_its_price_and_name_to_the_wrapped_plan [4 ms]
  Passed DanceSchool.Tests.SubscriptionAddOnTests.Add_ons_can_be_stacked_in_any_order_with_the_same_result [2 ms]
  Passed DanceSchool.Tests.SubscriptionAddOnTests.Extra_classes_add_on_changes_how_many_classes_can_be_attended [< 1 ms]
  Passed DanceSchool.Tests.SubscriptionAddOnTests.Discounts_still_apply_to_a_plan_wrapped_in_add_ons [< 1 ms]
  Passed DanceSchool.Tests.SubscriptionAddOnTests.Large_plan_discount_applies_to_passes_only_even_when_extra_classes_make_a_plan_large [< 1 ms]
  Passed DanceSchool.Tests.MimeKitAdapterTests.Adapter_translates_our_call_into_a_mime_message [2 ms]
  Passed DanceSchool.Tests.MimeKitAdapterTests.Every_call_produces_a_separate_email [3 ms]
  Passed DanceSchool.Tests.MimeKitAdapterTests.Enrollment_service_sends_through_the_adapter_without_knowing_it [27 ms]
  ... (27 more: Lab 1-2 tests and enrollment tests)

Test Run Successful.
Total tests: 41
     Passed: 41
```

---

## 6. The other structural patterns

- **Bridge** splits a class that varies in two independent dimensions into two hierarchies joined by a reference.
  Here it would fit reports: *what* is reported (weekly schedule, instructor load) × *how* it is rendered (console,
  Markdown, CSV). With only one report and one output, both sides would have a single class, and nothing would be bridged.
- **Facade** gives one simple entry point to a complex subsystem (`DanceSchoolFacade.Register(...)` calling the
  catalog, pricing, enrollment and notifications). `EnrollmentService` already plays this role for its use case; an
  extra facade would only forward calls.
- **Flyweight** shares immutable intrinsic state between many small objects (e.g. one shared `DanceStyleInfo` per
  style for millions of seats in an online booking system). We have a few dozen objects, so there is no memory to save.
- **Proxy** stands in for an object with the same interface to control access: a protection proxy over
  `INotificationSender` that only lets staff send bulk messages, a caching proxy over a remote price list, or a
  virtual proxy that loads a big schedule on first use. None of these needs exists in this in-memory application.

## 7. Conclusions

- **Composite** made single classes, courses and programs bookable through one interface. The harder part was
  making a booking of the composite *atomic*: a group must release the spots it already took when one part fails.
  A plain loop over the children would have left half-booked courses.
- **Decorator** replaced a combinatorial explosion of subclasses with three small wrappers. It also showed the main
  risk of the pattern: code that checks the concrete type (`is PerClassPass`) stops working once the object is
  wrapped. Exposing the plan inside the add-ons (`Plan`) and the class count (`IncludedClasses`) fixed it.
- **Adapter** isolated a third-party library behind an interface the services already used. Replacing MimeKit
  with another library (or a real SMTP server) would touch only one class.
- What we would design differently: `Enrollment` stores the booking as an interface, so the report has to ask the
  repository which enrollments *include* a class; a real system would store booked class ids explicitly. Courses
  also have no price of their own yet; that would be the next decorator or composite rule.
