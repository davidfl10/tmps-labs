# Dance School Management — Creational Design Patterns

**Course:** Software Design Techniques and Mechanisms (TMPS) · **Laboratory work no. 2**
**Author:** Florea David, FAF-242 · **Technology:** C# / .NET 10 (console application)

---

## 1. Objective

Extend the dance school system from [Lab 1](../Lab1/README.md) with **three creational design patterns**
and understand the rest of the family (Singleton, Factory Method, Object Pool).

| Pattern | Problem it solves in the project | Main classes |
|---|---|---|
| **Builder** | `DanceClass` needs 6 constructor arguments, some optional | `DanceClassBuilder` |
| **Prototype** | the same class repeats every week with only the date changed | `IPrototype<T>`, `DanceClass.Clone()/CloneAs()`, `ClassTemplateRegistry` |
| **Abstract Factory** | a notification needs a sender *and* a message format that fit the same channel | `INotificationFactory`, `EmailNotificationFactory`, `SmsNotificationFactory` |

The SOLID design of Lab 1 is kept: the new classes are added next to the code they serve, and services still
depend only on abstractions.

## 2. Project structure (changes from Lab 1)

```
Lab2/src/DanceSchool.App
├── Domain/
│   ├── IPrototype.cs                         Prototype interface
│   ├── DanceClass.cs                         + Clone() / CloneAs()        (Prototype)
│   └── Builders/DanceClassBuilder.cs         Builder
├── Abstractions/
│   ├── INotificationFactory.cs               Abstract Factory
│   └── IMessageFormatter.cs                  abstract product
├── Services/Scheduling/ClassTemplateRegistry.cs   prototype registry
├── Infrastructure/Notifications/
│   ├── Email/  EmailNotificationFactory + EmailNotificationSender + EmailMessageFormatter
│   └── Sms/    SmsNotificationFactory   + SmsNotificationSender   + SmsMessageFormatter
└── Infrastructure/Persistence/SeedData.cs    templates built with the Builder, schedule cloned from them
```

## 3. Why these three patterns

Choosing a pattern means matching it to the problem, not using every pattern from the list:

| Chosen | Instead of | Reason |
|---|---|---|
| **Builder** for `DanceClass` | Factory Method / Abstract Factory | Factories decide **which class** to create. There is only one `DanceClass`; the problem is **how to configure** it (many parameters, defaults, validation). |
| **Prototype** for `DanceClass` | Prototype for subscriptions | Subscriptions are immutable and cheap: one instance could simply be shared, so cloning them is pointless. `DanceClass` has mutable state (its roster) and a configuration that repeats every week, so it is the right candidate. |
| **Prototype** | Factory Method | Factory Method would need one creator subclass per product (a parallel hierarchy). Prototype creates new objects from configured *instances*, without new classes. |
| **Abstract Factory** for notifications | Factory Method | Factory Method creates **one** product. Here two products **must match** (sender + formatter). One factory per family guarantees that. |
| Dependency injection (Lab 1) | **Singleton** | `Program.cs` already creates one instance of every service and passes it in. That gives "a single instance" without a hidden global and keeps the code testable. |
| plain `new` | **Object Pool** | A pool only pays off for expensive objects (connections, threads). Our objects are cheap in-memory objects. |

Builder and Prototype work together: the Builder assembles each class **template** once, and the Prototype
registry clones it into every weekly **occurrence**.

```mermaid
flowchart LR
    B[DanceClassBuilder] -- Build --> T[(template in ClassTemplateRegistry)]
    T -- CloneAs week 0 --> C1[Salsa 19 Oct]
    T -- CloneAs week 1 --> C2[Salsa 26 Oct]
```

---

## 4. Builder

> *Separate the construction of a complex object from its representation, so the same construction process can create different representations.*

**Without Builder** the caller must remember the order of 6 positional arguments, and nothing helps with optional ones:

```csharp
// ❌ which one is the capacity? the style is redundant - it is the instructor's specialty anyway
new DanceClass(1, "Salsa Beginners", DanceStyle.Salsa, elena, new DateTime(2026, 10, 19, 18, 0, 0), 10);
```

**With Builder** every part is named, optional parts have defaults (style = instructor's specialty,
capacity = 12, id = 0 for templates), and `Build()` reports *all* missing required parts at once:

```csharp
var salsa = new DanceClassBuilder()
    .Named("Salsa Beginners")
    .TaughtBy(elena)                        // style defaults to Salsa
    .StartingAt(new DateTime(2026, 10, 19, 18, 0, 0))
    .WithCapacity(10)
    .Build();

new DanceClassBuilder().Named("Contemporary Flow").Build();
// InvalidOperationException: Cannot build a dance class, missing: instructor, start time.
```

```mermaid
classDiagram
    direction LR
    class DanceClassBuilder {
        +int DefaultCapacity$
        -int _id
        -string? _name
        -DanceStyle? _style
        -Instructor? _instructor
        -DateTime? _startsAt
        -int _capacity
        +WithId(int) DanceClassBuilder
        +Named(string) DanceClassBuilder
        +OfStyle(DanceStyle) DanceClassBuilder
        +TaughtBy(Instructor) DanceClassBuilder
        +StartingAt(DateTime) DanceClassBuilder
        +WithCapacity(int) DanceClassBuilder
        +Build() DanceClass
    }
    class DanceClass
    class SeedData {
        +CreateClassTemplates() ClassTemplateRegistry
    }
    SeedData ..> DanceClassBuilder : director
    DanceClassBuilder ..> DanceClass : creates
```

`SeedData.CreateClassTemplates()` plays the role of the **Director**: it knows the build steps for the school's
standard classes.

## 5. Prototype

> *Specify the kinds of objects to create using a prototypical instance, and create new objects by copying this prototype.*

**Without Prototype** every weekly occurrence repeats the full configuration, and a change (new instructor,
new capacity) has to be made in every place:

```csharp
// ❌ the same five arguments copied for every week
classes.Add(new DanceClass(1, "Salsa Beginners", DanceStyle.Salsa, elena, monday,             10));
classes.Add(new DanceClass(4, "Salsa Beginners", DanceStyle.Salsa, elena, monday.AddDays(7), 10));
```

**With Prototype** each class is configured once as a template; the registry clones it for any week:

```csharp
public DanceClass Clone()                              // exact deep copy
{
    var copy = CloneAs(Id, StartsAt);
    copy._enrolledStudentIds.UnionWith(_enrolledStudentIds);   // a NEW set with the same students
    return copy;
}

public DanceClass CloneAs(int id, DateTime startsAt) =>       // same configuration, new occurrence
    new(id, Name, Style, Instructor, startsAt, Capacity);

classes.Add(templates.CreateForWeek(SeedData.SalsaBeginners, id: 4, weeksAhead: 1));
```

**Shallow vs deep copy.** `MemberwiseClone()` would copy only the *reference* to `_enrolledStudentIds`, so the
two classes would share one roster: enrolling in next week's class would also fill this week's class.
`Clone()` creates a new set (deep copy). `Instructor` is an immutable record that stands for a real person,
so the copies share it on purpose. In the demo, *Hip-Hop Choreo* on 21 Oct is full (2/2), but Maria can still
enroll in the 28 Oct clone. Its roster is independent.

`IPrototype<T>` is used instead of .NET's `ICloneable` because `ICloneable.Clone()` returns `object` and does
not say whether the copy is shallow or deep.

```mermaid
classDiagram
    direction LR
    class IPrototype~T~ {
        <<interface>>
        +Clone() T
    }
    class DanceClass {
        -HashSet~int~ _enrolledStudentIds
        +Clone() DanceClass
        +CloneAs(int id, DateTime startsAt) DanceClass
    }
    class ClassTemplateRegistry {
        -Dictionary~string, DanceClass~ _templates
        +Register(string key, DanceClass template) void
        +CreateForWeek(string key, int id, int weeksAhead) DanceClass
    }
    IPrototype~T~ <|.. DanceClass
    ClassTemplateRegistry o-- "0..*" DanceClass : templates
    ClassTemplateRegistry ..> DanceClass : clones
```

The registry never returns a template itself, only clones, so no student can be enrolled into a template.

## 6. Abstract Factory

> *Provide an interface for creating families of related or dependent objects without specifying their concrete classes.*

**Without Abstract Factory** (Lab 1) the services wrote the message text themselves and received any
`INotificationSender`. The text was the same for every channel, so a long e-mail-style message could be sent as
an SMS, and nothing prevented pairing a sender with the wrong format:

```csharp
// ❌ format and channel chosen independently
_notifier.Send(student, $"You are enrolled in '{danceClass.Name}' ({danceClass.StartsAt:ddd dd MMM, HH:mm}) " +
                        $"Plan: {subscription.Name}. Price: {price:0.00} MDL.");
```

**With Abstract Factory** a service receives one factory and takes **both** products from it:

```csharp
public EnrollmentService(..., INotificationFactory notifications, ...)
{
    _notifier = notifications.CreateSender();
    _messages = notifications.CreateFormatter();
}
...
_notifier.Send(student, _messages.EnrollmentConfirmed(enrollment));

// composition root: switching the channel = passing another factory
new EnrollmentService(..., new EmailNotificationFactory(output), ...);
new AttendanceService(enrollments, new SmsNotificationFactory(output));
```

| Family | Sender | Formatter |
|---|---|---|
| E-mail | `[EMAIL -> address]` | full sentences: *"Dear Ana, you are enrolled in 'Salsa Beginners' (Mon 19 Oct, 18:00). Plan: … Price: 688.50 MDL."* |
| SMS | `[SMS -> phone]` | short, at most 160 characters: *"Enrolled: Salsa Beginners, Mon 19.10 18:00. Pay 688.50 MDL."* |

The concrete products are `internal`, so the only way to obtain them is through their factory. A family can't be
mixed by mistake. A new channel (e.g. Telegram) is a new factory with its two products, and no service changes (OCP).

```mermaid
classDiagram
    direction TB
    class INotificationFactory {
        <<interface>>
        +CreateSender() INotificationSender
        +CreateFormatter() IMessageFormatter
    }
    class INotificationSender {
        <<interface>>
        +Send(Student, string) void
    }
    class IMessageFormatter {
        <<interface>>
        +EnrollmentConfirmed(Enrollment) string
        +SubscriptionUsedUp(Enrollment) string
    }
    class EmailNotificationFactory
    class SmsNotificationFactory
    class EmailNotificationSender
    class EmailMessageFormatter
    class SmsNotificationSender
    class SmsMessageFormatter
    class EnrollmentService
    class AttendanceService

    INotificationFactory <|.. EmailNotificationFactory
    INotificationFactory <|.. SmsNotificationFactory
    INotificationSender <|.. EmailNotificationSender
    INotificationSender <|.. SmsNotificationSender
    IMessageFormatter <|.. EmailMessageFormatter
    IMessageFormatter <|.. SmsMessageFormatter
    EmailNotificationFactory ..> EmailNotificationSender : creates
    EmailNotificationFactory ..> EmailMessageFormatter : creates
    SmsNotificationFactory ..> SmsNotificationSender : creates
    SmsNotificationFactory ..> SmsMessageFormatter : creates
    EnrollmentService ..> INotificationFactory
    AttendanceService ..> INotificationFactory
```

## 7. The other creational patterns

- **Singleton** guarantees one instance with a global access point (`SchoolSettings.Instance`). It would fit a
  configuration object (school name, currency), but it is a hidden global dependency: it breaks DIP and makes tests
  share state. The composition root already gives us exactly one instance per service, so we don't use it.
- **Factory Method** lets subclasses decide which class to instantiate (`abstract ISubscription CreateSubscription()`
  in a `SubscriptionPlan` creator, overridden by `MonthlyPlan`, `TenClassPassPlan`…). It fits when a creator class has
  shared logic around a product that varies, at the cost of a parallel creator hierarchy. Abstract Factory is
  built from several factory methods, one per product of the family.
- **Object Pool** reuses expensive objects instead of creating and destroying them (database connections, SMS
  gateway sessions, threads). Clients `Acquire()` an object and `Release()` it back. Our in-memory objects are cheap,
  so a pool would only add complexity.

---

## 8. Running the project

```bash
cd Lab2
dotnet run --project src/DanceSchool.App   # run the demo
dotnet test                                # run the unit tests
```

### Sample output

```
=== 1. Builder (a class assembled step by step, defaults for the rest) ===
  OK    Ballet Kids: style Ballet, Sat 10:00, capacity 12
  ERROR Cannot build a dance class, missing: instructor, start time.

=== 2. Prototype (2 weeks of classes cloned from the templates) ===
  #1  Mon 19 Oct 18:00  Salsa Beginners  capacity 10
  #2  Tue 20 Oct 19:30  Bachata Sensual  capacity 8
  #3  Wed 21 Oct 17:00  Hip-Hop Choreo   capacity 2
  #4  Mon 26 Oct 18:00  Salsa Beginners  capacity 10
  ...

=== 3. Enrollments (e-mail notification family) ===
    [EMAIL -> ana.popescu@mail.md] Dear Ana, you are enrolled in 'Salsa Beginners' (Mon 19 Oct, 18:00). Plan: 10-class pass. Price: 688.50 MDL.
  OK    Ana Popescu -> Salsa Beginners (19 Oct)
  ...

=== 4. Business rules ===
  ERROR Class 'Hip-Hop Choreo' is full (2/2).
    [EMAIL -> maria.ceban@mail.md] Dear Maria, you are enrolled in 'Hip-Hop Choreo' (Wed 28 Oct, 17:00). Plan: 4-class pass. Price: 306.00 MDL.
  OK    Maria Ceban -> Hip-Hop Choreo (28 Oct)
  ...

=== 5. Check-ins (SMS notification family; Victor has a 2-class pass) ===
  Check-in #1 for Victor Lungu: welcome!
  Check-in #2 for Victor Lungu: welcome!
    [SMS -> +373 69 444 444] Your 2-class pass for Bachata Sensual is used up. Renew to keep dancing!
  Check-in #3 for Victor Lungu: denied
```

### Tests

25 xUnit tests: the 12 from Lab 1 (now using a `FakeNotificationFactory`) plus
- **Builder:** all parts set, defaults, every missing part reported, each `Build()` returns a new object;
- **Prototype:** clone copies configuration and roster, rosters stay independent (deep copy), `CloneAs` gives an
  empty roster, the registry clones per week and rejects unknown or duplicate keys;
- **Abstract Factory:** each family sends to its own address in its own format, SMS never exceeds 160 characters.

## 9. Conclusions

- **Builder** made class creation readable and safe: named steps, defaults and one place for validation.
- **Prototype** removed the repeated configuration of weekly classes. It also showed why a deep copy matters
  for objects with mutable state.
- **Abstract Factory** turned "which channel" into a single decision in the composition root. A sender and
  its message format always come from the same family.
- The patterns were chosen by the problem they solve. Prototype was rejected for immutable subscriptions,
  and Singleton and Object Pool were rejected because they would add global state or complexity without a benefit.
