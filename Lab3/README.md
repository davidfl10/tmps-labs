# Dance School Management — Structural Design Patterns

**Course:** Software Design Techniques and Mechanisms (TMPS) · **Laboratory work no. 3** (task: *Laboratory Work No. 2 — Structural Design Patterns*)
**Author:** Florea David, FAF-242 · **Technology:** C# / .NET 10 (console application)

---

## 1. Objective

Extend the dance school system from [Lab 2](../Lab2/README.md) with **three structural design patterns** that work
together on one execution path, and understand the rest of the family (Bridge, Facade, Flyweight, Proxy).

| Pattern | Problem it solves in the project | Main classes |
|---|---|---|
| **Composite** | the school sells single classes *and* courses made of classes (and programs made of courses), and every booking must work the same way for both | `IScheduleComponent`, `DanceClass` (leaf), `Course` (composite) |
| **Decorator** | a plan can be sold with any combination of extras (locker, shoe rental, extra classes); a subclass per combination would explode | `SubscriptionAddOn`, `LockerAddOn`, `ShoeRentalAddOn`, `ExtraClassesAddOn` |
| **Adapter** | the simulated e-mail channel is replaced by **MimeKit**, a third-party library with a completely different API, without changing the services that send notifications | `MimeKitEmailSender` (adapter), MimeKit's `MimeMessage` / `MailboxAddress` / `TextPart` (adaptee) |

The detailed report (class diagrams, code, tests, conclusions) is in **[REPORT.md](REPORT.md)**.

## 2. Why these three patterns

| Chosen | Instead of | Reason |
|---|---|---|
| **Composite** for bookings | Bridge | The real variation in the schedule is *one class vs. a group of classes*, a part-whole tree. Bridge separates two independent dimensions; there is no second dimension here. |
| **Decorator** for add-ons | subclasses (`PassWithLocker`, `PassWithLockerAndShoes`…) | 3 plans × 3 add-ons in any combination would need dozens of classes. Decorators are combined at runtime, and the plan code is not touched. |
| **Adapter** for e-mail | writing our own SMTP/MIME code | MimeKit is a real, widely used library that we cannot change. The services already depend on `INotificationSender`; an adapter is the only place that knows MimeKit. |
| — | **Facade** | `EnrollmentService` already is the single entry point of the use case. A facade over it would only forward calls. |
| — | **Proxy** | Nothing is expensive to create or needs access control in a console app with in-memory data. |
| — | **Flyweight** | We have tens of objects, not millions: there is no memory problem to solve. |

## 3. How the patterns interact

One call, `EnrollmentService.Enroll(student, booking, subscription)`, goes through all three structural patterns and
reuses the creational ones from Lab 2:

```mermaid
flowchart LR
    P[Program / client] -->|"Enroll(1, latinMix, new LockerAddOn(new PerClassPass(10)))"| ES[EnrollmentService]
    ES -->|"ClassCount, AddStudent"| C["IScheduleComponent<br/>Course 'Latin Mix' (Composite)"]
    C --> C1[Course 'Salsa - 2 weeks'] --> L1[DanceClass x2]
    C --> C2[Course 'Bachata - 2 weeks'] --> L2[DanceClass x2]
    ES -->|"CanAttend, BasePrice, IncludedClasses"| D["ISubscription<br/>LockerAddOn → PerClassPass (Decorator)"]
    ES -->|Send| A["INotificationSender<br/>MimeKitEmailSender (Adapter)"]
    A --> M[(MimeKit: MimeMessage → .eml)]
    AF["MimeKitEmailNotificationFactory<br/>(Abstract Factory, Lab 2)"] -. creates .-> A
    PR["ClassTemplateRegistry + DanceClassBuilder<br/>(Prototype + Builder, Lab 2)"] -. create .-> L1
```

`EnrollmentService` only knows the three interfaces (`IScheduleComponent`, `ISubscription`, `INotificationSender`).

## 4. Project structure (changes from Lab 2)

```
Lab3/src/DanceSchool.App
├── Domain/
│   ├── Schedule/
│   │   ├── IScheduleComponent.cs            Composite: component
│   │   └── Course.cs                        Composite: composite
│   ├── DanceClass.cs                        + implements IScheduleComponent (leaf)
│   ├── Enrollment.cs                        books an IScheduleComponent instead of a DanceClass
│   └── Subscriptions/
│       ├── ISubscription.cs                 + IncludedClasses (Decorator: component)
│       └── AddOns/
│           ├── SubscriptionAddOn.cs         Decorator: base decorator
│           ├── LockerAddOn.cs               concrete decorator
│           ├── ShoeRentalAddOn.cs           concrete decorator
│           └── ExtraClassesAddOn.cs         concrete decorator (changes behavior)
├── Abstractions/ICourseCatalog.cs           courses on sale
├── Infrastructure/
│   ├── Notifications/MimeKitEmail/
│   │   ├── MimeKitEmailSender.cs            Adapter
│   │   └── MimeKitEmailNotificationFactory.cs   Abstract Factory that creates the adapter
│   └── Persistence/
│       ├── InMemoryCourseCatalog.cs
│       └── SeedData.cs                      + PopulateCourses (builds the course trees)
├── Presentation/CourseCatalogPrinter.cs     Composite client (prints the trees)
└── Services/
    ├── EnrollmentService.cs                 books any IScheduleComponent
    └── Pricing/LargePassDiscount.cs         finds the pass inside the add-ons (SubscriptionAddOn.Plan)
```

## 5. Running the project

Requires the .NET 10 SDK. MimeKit is restored from NuGet on the first build.

```bash
cd Lab3
dotnet run --project src/DanceSchool.App   # run the demo
dotnet test                                # run the 41 unit tests
```

E-mails sent through the adapter are written as standard `.eml` files to
`src/DanceSchool.App/bin/Debug/net10.0/outbox/` (they open in any mail client).

### Sample output

```
=== 2. Composite: courses made of classes, and a program made of courses ===
  ...
  Latin Mix                           4 class(es)  from Mon 19 Oct 18:00  free spots 8
    Salsa Beginners - 2 weeks         2 class(es)  from Mon 19 Oct 18:00  free spots 10
      Salsa Beginners                 1 class(es)  from Mon 19 Oct 18:00  free spots 10
      Salsa Beginners                 1 class(es)  from Mon 26 Oct 18:00  free spots 10
    Bachata Sensual - 2 weeks         2 class(es)  from Tue 20 Oct 19:30  free spots 8
      Bachata Sensual                 1 class(es)  from Tue 20 Oct 19:30  free spots 8
      Bachata Sensual                 1 class(es)  from Tue 27 Oct 19:30  free spots 8

=== 3. Decorator: add-ons stacked around a plan at runtime ===
  10-class pass                                        base  900.00 MDL  classes  10  Ana pays  688.50 MDL
  10-class pass + locker                               base  960.00 MDL  classes  10  Ana pays  734.40 MDL
  10-class pass + locker + shoe rental                 base 1000.00 MDL  classes  10  Ana pays  765.00 MDL
  2-class pass + 2 extra classes                       base  320.00 MDL  classes   4  Ana pays  272.00 MDL

=== 4. All together: book a Composite with a decorated plan, confirmed through the MimeKit Adapter ===
    [EMAIL via MimeKit -> ana.popescu@mail.md] Dear Ana, you are enrolled in 'Latin Mix' (4 classes, first on Mon 19 Oct, 18:00). Plan: 10-class pass + locker. Price: 734.40 MDL.
  OK    Ana Popescu -> Latin Mix (4 classes)
  ...
  ERROR A 2-class pass does not cover the 4 classes of 'Latin Mix'.
    [EMAIL via MimeKit -> victor.lungu@mail.md] Dear Victor, you are enrolled in 'Latin Mix' (4 classes, first on Mon 19 Oct, 18:00). Plan: 2-class pass + 2 extra classes. Price: 320.00 MDL.
  OK    Victor Lungu -> Latin Mix (4 classes)

=== 5. Composite booking is all or nothing ===
  ERROR Class 'Hip-Hop Choreo' on 21 Oct is full (2/2).
  Before: 'Salsa Beginners' on 19 Oct has 8 free spots
  ERROR Student #2 is already enrolled in 'Salsa Beginners' on 26 Oct.
  After:  'Salsa Beginners' on 19 Oct has 8 free spots (rolled back)

=== 6. Check-ins (SMS family): Victor's 2-class pass + 2 extra classes ===
  Check-in at class #1 for Victor Lungu: welcome!
  ...
  Check-in at class #5 for Victor Lungu: welcome!
    [SMS -> +373 69 444 444] Your 2-class pass + 2 extra classes for Latin Mix is used up. Renew to keep dancing!
  Check-in at class #5 for Victor Lungu: denied
```

A saved e-mail (`outbox/*.eml`), produced by MimeKit:

```
From: Dance School <office@dance-school.md>
Subject: Dance School
To: Maria Ceban <maria.ceban@mail.md>
MIME-Version: 1.0
Content-Type: text/plain; charset=utf-8

Dear Maria, you are enrolled in 'Hip-Hop Choreo - 2 weeks' (2 classes, first on Wed 21 Oct, 17:00). Plan: unlimited monthly subscription. Price: 850.00 MDL.
```

### Tests

41 xUnit tests: the 25 from Lab 2 (adapted to bookings) plus at least two per new pattern —
`CourseCompositeTests`, `SubscriptionAddOnTests`, `MimeKitAdapterTests`, and two enrollment tests that use
all three together. The list with what each test proves is in [REPORT.md](REPORT.md).

Message formatters now always use the invariant culture, so prices are written `734.40` on any machine (the Lab 2 tests
failed on a computer with a Romanian locale, which writes `734,40`).
