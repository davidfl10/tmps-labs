# Dance School Management — Behavioral Design Patterns

**Course:** Software Design Techniques and Mechanisms (TMPS) · **Laboratory work no. 4** (task: *Laboratory Work No. 3 — Behavioral Design Patterns*)
**Author:** Florea David, FAF-242 · **Technology:** C# / .NET 10 (console application)

---

## 1. Objective

Extend the dance school system from [Lab 3](../Lab3/README.md) with **three behavioral design patterns** that work
together, let the application change its behavior at runtime from user input, and understand the rest of the family.

| Pattern | Problem it solves in the project | Main classes |
|---|---|---|
| **State** | an enrollment goes through a lifecycle (pending payment → active → frozen → used up / cancelled) and every front-desk action is allowed only in some states | `Enrollment` (context), `IEnrollmentState`, `PendingPaymentState`, `ActiveState`, `FrozenState`, `UsedUpState`, `CancelledState` |
| **Command** | the receptionist's requests must be recorded and the latest mistakes undone (wrong booking, wrong check-in, early payment) | `ICommand`, `IUndoableCommand`, `FrontDeskInvoker`, `EnrollCommand`, `PayCommand`, `CheckInCommand`, `FreezeCommand`, `ResumeCommand`, `CancelCommand` |
| **Observer** | several parts of the school must react to every status change (student notification, audit, revenue) without the enrollment knowing them | `IEnrollmentEvents` / `EnrollmentEvents` (subject), `IEnrollmentObserver`, `StudentNotifier`, `AuditLog`, `RevenueTracker` |

The detailed report (class diagrams, code, tests, conclusions) is in **[REPORT.md](REPORT.md)**.

## 2. Why these three patterns

The three form the chain the task describes: **a Command executed by the user changes an object's State, and the
change is announced to Observers.**

| Chosen | Instead of | Reason |
|---|---|---|
| **State** for `Enrollment` | `switch (status)` in every method | Seven actions × five statuses. With a switch, every new status means editing every method. With State each status is a class that lists only the transitions it allows. |
| **Command** for front-desk actions | calling services directly | A request turned into an object can be kept in a history and undone in reverse order. Each command pairs an action with its inverse (pay ↔ refund, freeze ↔ resume, check-in ↔ undo check-in). |
| **Observer** for status changes | calling the notifier, audit and revenue from each state | States would depend on every reaction, and adding one (e.g. statistics) would edit all states. Observers subscribe and unsubscribe at runtime. |
| (discount policies, Lab 1) | **Strategy** | Already present: `IDiscountPolicy` implementations are interchangeable algorithms given to `PriceCalculator`. Counting it again would add nothing new. |
| — | **Chain of Responsibility** | Check-in rules are already decided by the enrollment's state; a chain of validators would duplicate that. |
| — | **Memento** | Undo is done by inverse commands, which keep the state machine's rules. Restoring a snapshot would bypass them (and the booked spots). |
| — | **Visitor** | Fits the Composite schedule (new reports over classes and courses), but the demo needs only one report. |

## 3. How the patterns interact

```mermaid
sequenceDiagram
    actor R as Receptionist
    participant C as FrontDeskConsole
    participant I as FrontDeskInvoker
    participant P as PayCommand
    participant E as Enrollment (context)
    participant S as PendingPaymentState
    participant H as EnrollmentEvents (subject)
    participant O as AuditLog / RevenueTracker / StudentNotifier
    R->>C: "pay 1 1"
    C->>I: Execute(new PayCommand(enrollment))
    I->>P: Execute()
    P->>E: Pay()
    E->>S: Pay(this)
    S->>E: TransitionTo(new ActiveState())
    E->>H: Publish(PendingPayment → Active)
    H->>O: OnStatusChanged(change)
    O-->>R: [AUDIT] ..., [REVENUE] +734.40 MDL, [EMAIL via MimeKit] ...
    I->>I: push PayCommand on the undo stack
```

The patterns of the earlier labs are used on the same path: the booking is a **Composite** course, the plan is wrapped
in **Decorator** add-ons parsed from the typed line, `StudentNotifier` gets its channel from an **Abstract Factory**,
and the e-mail channel is the MimeKit **Adapter**.

**Behavior changed at runtime (advanced requirement A).** The front desk reads requests typed by the user:
each line becomes a command; `undo` takes back the latest one; `off sms` / `on email` unsubscribe and subscribe
observers while the program runs; the plan and its add-ons (`pass:2 +extra:2 +locker`) are chosen from the input.

## 4. Project structure (changes from Lab 3)

```
Lab4/src/DanceSchool.App
├── Domain/
│   ├── Enrollment.cs                        State: context (+ publishes every transition)
│   ├── States/
│   │   ├── IEnrollmentState.cs              State: state interface
│   │   ├── EnrollmentState.cs               base: every action forbidden by default
│   │   ├── PendingPaymentState.cs  ActiveState.cs  FrozenState.cs  UsedUpState.cs  CancelledState.cs
│   │   └── EnrollmentStatus.cs              names of the states (for events and reports)
│   └── Events/
│       ├── IEnrollmentEvents.cs             Observer: subject interface
│       ├── IEnrollmentObserver.cs           Observer: observer interface
│       └── EnrollmentStatusChange.cs        the event
├── Services/
│   ├── Observers/
│   │   ├── EnrollmentEvents.cs              Observer: concrete subject
│   │   └── StudentNotifier.cs  AuditLog.cs  RevenueTracker.cs   concrete observers
│   ├── FrontDesk/
│   │   ├── ICommand.cs  IUndoableCommand.cs Command: command interfaces
│   │   ├── FrontDeskInvoker.cs              Command: invoker (history + undo stack)
│   │   └── Commands/                        Enroll, Pay, CheckIn, Freeze, Resume, Cancel
│   ├── EnrollmentService.cs                 receiver (+ Withdraw), creates enrollments with the subject
│   └── AttendanceService.cs                 receiver (check-in decided by the state)
└── Presentation/
    ├── FrontDeskConsole.cs                  reads typed requests, switches observers on/off
    ├── FrontDeskCommandFactory.cs           turns a typed line into a command
    └── SubscriptionParser.cs                "pass:10 +locker" -> decorated plan
```

## 5. Running the project

Requires the .NET 10 SDK.

```bash
cd Lab4
dotnet run --project src/DanceSchool.App   # scripted demo, then your turn at the front desk
dotnet test                                # run the 62 unit tests
```

After the scripted demo the program waits for your requests. Example session:

```
> help
  enroll   <student> <class id | course key> <plan> [add-ons]
  pay      <student> <class id>
  checkin  <student> <class id>
  freeze   <student> <class id>
  resume   <student> <class id>
  cancel   <student> <class id>  (final, cannot be undone)
  undo     take back the latest undoable request
  history  list what was done
  on/off   <audit|revenue|email|sms>  subscribe / unsubscribe an observer
  exit     leave the front desk
  plans:   monthly | unlimited | pass:N   [+locker] [+shoes] [+extra:N]
> enroll 3 salsa-course unlimited +shoes
> pay 3 1
> undo
> exit
```

Course keys: `salsa-course`, `bachata-course`, `hiphop-course`, `latin-mix`; class ids 1–6 are shown in the schedule.

### Sample output (scripted part)

```
=== 1. Command + State + Observer: enroll, pay, check in ===
> enroll 1 latin-mix pass:10 +locker
    [EMAIL via MimeKit -> ana.popescu@mail.md] Dear Ana, you are enrolled in 'Latin Mix' (4 classes, first on Mon 19 Oct, 18:00). Plan: 10-class pass + locker. Price: 734.40 MDL.
  OK    enroll student #1 in 'Latin Mix' with 10-class pass + locker
> checkin 1 1
  ERROR Cannot check in with the enrollment of Ana Popescu in 'Latin Mix': it is PendingPayment.
> pay 1 1
    [AUDIT] Ana Popescu / Latin Mix: PendingPayment -> Active
    [REVENUE] +734.40 MDL, collected 734.40 MDL
    [SMS -> +373 69 111 111] Latin Mix: active. See you in class!
  OK    payment of 734.40 MDL by Ana Popescu

=== 2. Undo: the receptionist takes back the latest mistakes ===
> pay 2 3
    [AUDIT] Ion Rusu / Hip-Hop Choreo - 2 weeks: PendingPayment -> Active
    [REVENUE] +600.00 MDL, collected 1654.40 MDL
    [SMS -> +373 69 222 222] Hip-Hop Choreo - 2 weeks: active. See you in class!
  OK    payment of 600.00 MDL by Ion Rusu
> undo
    [AUDIT] Ion Rusu / Hip-Hop Choreo - 2 weeks: Active -> PendingPayment
    [REVENUE] -600.00 MDL, collected 1054.40 MDL
    [SMS -> +373 69 222 222] Hip-Hop Choreo - 2 weeks: waiting for payment, 600.00 MDL.
  Undone: payment of 600.00 MDL by Ion Rusu
> undo
    [AUDIT] Ion Rusu / Hip-Hop Choreo - 2 weeks: PendingPayment -> Cancelled
    [SMS -> +373 69 222 222] Hip-Hop Choreo - 2 weeks: cancelled.
  Undone: enroll student #2 in 'Hip-Hop Choreo - 2 weeks' with monthly subscription (8 classes)

=== 3. Observers switched at runtime: Victor asks for e-mails instead of SMS ===
> off sms
  sms notifications unsubscribed
> on email
  email notifications subscribed
> freeze 4 1
    [AUDIT] Victor Lungu / Latin Mix: Active -> Frozen
    [EMAIL via MimeKit -> victor.lungu@mail.md] Dear Victor, your enrollment in 'Latin Mix' is frozen. Your classes are kept until you resume it.
  OK    freeze of Victor Lungu in 'Latin Mix'
> checkin 4 2
  ERROR Cannot check in with the enrollment of Victor Lungu in 'Latin Mix': it is Frozen.
  ...
> checkin 4 5
    [AUDIT] Victor Lungu / Latin Mix: Active -> UsedUp
    [EMAIL via MimeKit -> victor.lungu@mail.md] Dear Victor, your enrollment in 'Latin Mix' is used up (2-class pass + 2 extra classes). Renew it to keep dancing!
  OK    check-in of student #4 at class #5

=== 4. A final command clears the undo history ===
> cancel 1 1
    [AUDIT] Ana Popescu / Latin Mix: Active -> Cancelled
    [EMAIL via MimeKit -> ana.popescu@mail.md] Dear Ana, your enrollment in 'Latin Mix' was cancelled.
  OK    cancellation of Ana Popescu in 'Latin Mix'
> undo
  Nothing to undo.
```

### Tests

62 xUnit tests: the 41 from Lab 3 (adapted: enrollments now start as *pending payment*) plus at least two per new
pattern — `EnrollmentStateTests`, `FrontDeskInvokerTests`, `EnrollmentObserverTests` — and
`FrontDeskConsoleTests` for the runtime behavior driven by typed input. See [REPORT.md](REPORT.md).
