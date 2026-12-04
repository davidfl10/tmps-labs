# Report — Behavioral Design Patterns

**Laboratory work no. 4** (task: *Laboratory Work No. 3 — Behavioral Design Patterns*) · Florea David, FAF-242

## 1. Domain description

The application manages a dance school. Students book single classes or courses (Composite, Lab 3) with a plan that
can carry add-ons (Decorator, Lab 3), and are notified by e-mail through MimeKit (Adapter, Lab 3) or by SMS
(Abstract Factory families, Lab 2). This lab models the **front desk**: a booking first waits for payment, becomes
active, can be frozen (holiday, injury) and resumed, is used up after the last class of the plan, or is cancelled.
The receptionist types requests (enroll, pay, check in, freeze, resume, cancel), can undo the latest ones, and
chooses which notifications are sent.

**Pattern interaction.** Every typed request becomes a **Command** run by the `FrontDeskInvoker`. The command
calls its receiver, which delegates to the enrollment's current **State**. When the state changes, the enrollment
publishes the change to the **Observer** subject, and the subscribed observers send a message, write the audit log
and update the revenue. The sequence diagram in the [README](README.md#3-how-the-patterns-interact) shows the
full path for `pay 1 1`.

**Behavior changed at runtime.** Commands, plans with add-ons and observer subscriptions are all chosen from the
user's input while the program runs (`off sms`, `on email`, `undo`, `enroll 4 latin-mix pass:2 +extra:2`).

---

## 2. State

**Problem.** In Lab 3 an `Enrollment` was only a counter of attended classes. The front desk needs a lifecycle with
rules that depend on it: a student can't attend before paying, can't pay twice, can't attend while the enrollment is
frozen, and a cancelled enrollment can't be touched again. Written with an enum, each of the 7 actions would contain
a `switch` over 5 statuses, and a new status would mean editing all 7 methods.

**Solution.** `Enrollment` (context) holds an `IEnrollmentState` and delegates every action to it. Each state class
overrides only the actions it allows and decides the next state; the base class rejects everything else.

```mermaid
classDiagram
    direction TB
    class Enrollment {
        <<Context>>
        -IEnrollmentState _state
        -IEnrollmentEvents _events
        +EnrollmentStatus Status
        +int ClassesAttended
        +Pay() void
        +RefundPayment() void
        +CheckIn() void
        +UndoCheckIn() void
        +Freeze() void
        +Resume() void
        +Cancel() void
        ~TransitionTo(IEnrollmentState next) void
    }
    class IEnrollmentState {
        <<interface State>>
        +EnrollmentStatus Status
        +Pay(Enrollment) void
        +RefundPayment(Enrollment) void
        +CheckIn(Enrollment) void
        +UndoCheckIn(Enrollment) void
        +Freeze(Enrollment) void
        +Resume(Enrollment) void
        +Cancel(Enrollment) void
    }
    class EnrollmentState {
        <<abstract>>
        +every action throws "forbidden"
        #CancelBooking(Enrollment)$ void
    }
    class PendingPaymentState {
        <<ConcreteState>>
        +Pay() → Active
        +Cancel() → Cancelled
    }
    class ActiveState {
        <<ConcreteState>>
        +CheckIn() → Active / UsedUp
        +UndoCheckIn()
        +RefundPayment() → PendingPayment
        +Freeze() → Frozen
        +Cancel() → Cancelled
    }
    class FrozenState {
        <<ConcreteState>>
        +Resume() → Active
        +Cancel() → Cancelled
    }
    class UsedUpState {
        <<ConcreteState>>
        +UndoCheckIn() → Active
    }
    class CancelledState {
        <<ConcreteState>>
    }
    Enrollment o-- "1" IEnrollmentState : current state
    IEnrollmentState <|.. EnrollmentState
    EnrollmentState <|-- PendingPaymentState
    EnrollmentState <|-- ActiveState
    EnrollmentState <|-- FrozenState
    EnrollmentState <|-- UsedUpState
    EnrollmentState <|-- CancelledState
```

```mermaid
stateDiagram-v2
    [*] --> PendingPayment : enroll
    PendingPayment --> Active : pay
    Active --> PendingPayment : refund (before 1st class)
    Active --> Frozen : freeze
    Frozen --> Active : resume
    Active --> UsedUp : check-in of the last class
    UsedUp --> Active : undo check-in
    PendingPayment --> Cancelled : cancel
    Active --> Cancelled : cancel
    Frozen --> Cancelled : cancel
    Cancelled --> [*]
```

**Code** — [`Domain/Enrollment.cs`](src/DanceSchool.App/Domain/Enrollment.cs),
[`Domain/States/ActiveState.cs`](src/DanceSchool.App/Domain/States/ActiveState.cs)

```csharp
// Enrollment (context): no if/switch, every action goes to the current state
public void Pay() => _state.Pay(this);
public void CheckIn() => _state.CheckIn(this);
public void Freeze() => _state.Freeze(this);

internal void TransitionTo(IEnrollmentState next)
{
    var from = _state.Status;
    _state = next;
    _events.Publish(new EnrollmentStatusChange(this, from, next.Status));
}

// ActiveState: decides what a check-in means and which state comes next
public override void CheckIn(Enrollment enrollment)
{
    enrollment.AddAttendance();
    if (!enrollment.Subscription.CanAttend(enrollment.ClassesAttended))
        enrollment.TransitionTo(new UsedUpState());
}

public override void Freeze(Enrollment enrollment) => enrollment.TransitionTo(new FrozenState());
```

The context only forwards; the transitions are inside the state classes. `EnrollmentState` throws for every action by
default, so a state allows only what it overrides, and forbidden actions are rejected without changing anything.
`EnrollmentStatus` only names the states for events and reports; no behavior depends on it.

**Unit tests** — [`EnrollmentStateTests.cs`](tests/DanceSchool.Tests/EnrollmentStateTests.cs)

| Test | What it proves |
|---|---|
| `Valid_transitions_move_through_the_lifecycle` | pay → freeze → resume → cancel visits PendingPayment, Active, Frozen, Active, Cancelled |
| `Forbidden_actions_are_rejected_and_leave_the_state_unchanged` | check-in before paying, paying twice, check-in while frozen all throw; the state and attendance stay the same |
| `Last_class_of_the_plan_moves_the_enrollment_to_used_up` | the 2nd check-in on a 2-class pass moves to UsedUp, a 3rd is rejected, undoing it returns to Active |
| `Refund_is_only_possible_before_the_first_class` | the same action is rejected or allowed depending on the data inside the state |
| `Cancelled_is_final_and_gives_the_spots_back` | cancelling releases the booked spots and every later action is rejected |
| `A_frozen_enrollment_can_be_cancelled_and_gives_the_spots_back` | Frozen → Cancelled is allowed and also frees the spots |

---

## 3. Command

**Problem.** The receptionist makes mistakes: books the wrong course, checks in the wrong student, takes a payment
too early. Calling the services directly leaves no trace of what was done and no way to take it back.

**Solution.** Each request is a command object with `Execute()` and, when it can be taken back, `Undo()`. The
`FrontDeskInvoker` runs commands, keeps a history, and stacks the undoable ones. The business logic stays in the
receivers (`EnrollmentService`, `AttendanceService`, `Enrollment`); a command only remembers what to call and how
to reverse it. A cancellation frees spots that someone else may take at once, so it is final: it is not undoable
and it clears the undo stack.

```mermaid
classDiagram
    direction TB
    class ICommand {
        <<interface Command>>
        +string Description
        +Execute() void
    }
    class IUndoableCommand {
        <<interface>>
        +Undo() void
    }
    class FrontDeskInvoker {
        <<Invoker>>
        -Stack~IUndoableCommand~ _undoStack
        -List~string~ _history
        +Execute(ICommand command) void
        +Undo() string?
        +bool CanUndo
    }
    class EnrollCommand {
        <<ConcreteCommand>>
        -Enrollment? _enrollment
        +Execute()  Enroll
        +Undo()  Withdraw
    }
    class PayCommand {
        <<ConcreteCommand>>
        +Execute()  Pay
        +Undo()  RefundPayment
    }
    class CheckInCommand {
        <<ConcreteCommand>>
        +Execute()  CheckIn
        +Undo()  UndoCheckIn
    }
    class FreezeCommand {
        <<ConcreteCommand>>
        +Execute()  Freeze
        +Undo()  Resume
    }
    class ResumeCommand {
        <<ConcreteCommand>>
        +Execute()  Resume
        +Undo()  Freeze
    }
    class CancelCommand {
        <<ConcreteCommand, final>>
        +Execute()  Cancel
    }
    class EnrollmentService {
        <<Receiver>>
        +Enroll(...) Enrollment
        +Withdraw(Enrollment) void
    }
    class AttendanceService {
        <<Receiver>>
        +CheckIn(int, int) Enrollment
    }
    class Enrollment {
        <<Receiver>>
    }
    class FrontDeskConsole {
        <<Client>>
        +AddCommand(string verb, string usage, Func create) void
        +Handle(string line) void
    }
    ICommand <|-- IUndoableCommand
    IUndoableCommand <|.. EnrollCommand
    IUndoableCommand <|.. PayCommand
    IUndoableCommand <|.. CheckInCommand
    IUndoableCommand <|.. FreezeCommand
    IUndoableCommand <|.. ResumeCommand
    ICommand <|.. CancelCommand
    FrontDeskInvoker o-- ICommand : runs, keeps undoable
    EnrollCommand --> EnrollmentService
    CheckInCommand --> AttendanceService
    PayCommand --> Enrollment
    FreezeCommand --> Enrollment
    ResumeCommand --> Enrollment
    CancelCommand --> Enrollment
    FrontDeskConsole ..> FrontDeskInvoker
    FrontDeskConsole ..> ICommand : creates
```

**Code** — [`Services/FrontDesk/FrontDeskInvoker.cs`](src/DanceSchool.App/Services/FrontDesk/FrontDeskInvoker.cs),
[`Commands/EnrollCommand.cs`](src/DanceSchool.App/Services/FrontDesk/Commands/EnrollCommand.cs)

```csharp
public void Execute(ICommand command)
{
    command.Execute(); // if it throws, nothing is recorded

    _history.Add(command.Description);
    if (command is IUndoableCommand undoable)
        _undoStack.Push(undoable);
    else
        _undoStack.Clear(); // a final action: older commands can no longer be undone safely
}

public string? Undo()
{
    if (!_undoStack.TryPeek(out var command))
        return null;

    command.Undo(); // if it throws, the command stays on the stack
    _undoStack.Pop();
    _history.Add($"undo: {command.Description}");
    return command.Description;
}

// EnrollCommand: remembers the result of Execute so Undo can reverse exactly that booking
public void Execute() => _enrollment = _receiver.Enroll(_studentId, _booking, _subscription);
public void Undo() => _receiver.Withdraw(_enrollment ?? throw new InvalidOperationException("Not executed yet."));
```

The invoker knows commands only through their interfaces, so a new request type is a new class plus one
`AddCommand(...)` line in `Program.cs`. Undo calls the receivers' inverse operations, so it passes through the
**State** rules too: undoing a payment after a class was attended is refused, just like calling
`RefundPayment()` directly.

**Unit tests** — [`FrontDeskInvokerTests.cs`](tests/DanceSchool.Tests/FrontDeskInvokerTests.cs),
[`FrontDeskConsoleTests.cs`](tests/DanceSchool.Tests/FrontDeskConsoleTests.cs)

| Test | What it proves |
|---|---|
| `Executing_and_undoing_a_command_restores_the_original_state` | pay then undo brings the enrollment back to PendingPayment |
| `Freeze_and_resume_undo_each_other` | undoing a resume freezes again, undoing the freeze makes the enrollment active again |
| `Commands_are_undone_in_reverse_order` | check-in, payment, enrollment are undone last-first; the spot is free and the record is gone |
| `A_failed_command_is_not_recorded` | a check-in rejected by the state is neither in the history nor on the undo stack |
| `A_final_command_clears_the_undo_history` | after a cancellation nothing can be undone |
| `FrontDeskConsoleTests.Typed_requests_are_executed_and_can_be_undone` | typed lines become commands (with a decorated plan) and `undo` reverses the payment |
| `FrontDeskConsoleTests.Bad_input_is_reported_without_stopping_the_desk` | unknown requests and plans are reported, the next request still works |
| `FrontDeskConsoleTests.Typed_class_counts_must_be_within_the_limit` | `pass:2147483647` or `+extra:101` is rejected (1–100), so class counts cannot overflow |

---

## 4. Observer

**Problem.** When an enrollment changes state, several things must happen: the student is told (by e-mail or
SMS), the change is written to an audit log, and the revenue is updated. If the states called these directly, every
state would depend on every reaction, and switching SMS off for a student would mean changing code.

**Solution.** `Enrollment.TransitionTo` publishes an `EnrollmentStatusChange` to `IEnrollmentEvents` (subject). The
subject forwards it to the observers subscribed at that moment, known only through `IEnrollmentObserver`. Observers
are subscribed in `Program.cs` and switched on and off at runtime from the console (`on email`, `off sms`).

```mermaid
classDiagram
    direction TB
    class IEnrollmentEvents {
        <<interface Subject>>
        +Subscribe(IEnrollmentObserver) void
        +Unsubscribe(IEnrollmentObserver) void
        +Publish(EnrollmentStatusChange) void
    }
    class EnrollmentEvents {
        <<ConcreteSubject>>
        -List~IEnrollmentObserver~ _observers
        +Publish(EnrollmentStatusChange) void
    }
    class IEnrollmentObserver {
        <<interface Observer>>
        +OnStatusChanged(EnrollmentStatusChange change) void
    }
    class StudentNotifier {
        <<ConcreteObserver>>
        -INotificationSender _sender
        -IMessageFormatter _messages
    }
    class AuditLog {
        <<ConcreteObserver>>
        +IReadOnlyList~string~ Entries
    }
    class RevenueTracker {
        <<ConcreteObserver>>
        +decimal Collected
    }
    class EnrollmentStatusChange {
        <<record>>
        +Enrollment Enrollment
        +EnrollmentStatus From
        +EnrollmentStatus To
    }
    class Enrollment {
        -IEnrollmentEvents _events
        ~TransitionTo(IEnrollmentState) void
    }
    class INotificationFactory {
        <<interface, Lab 2>>
    }
    IEnrollmentEvents <|.. EnrollmentEvents
    EnrollmentEvents o-- "0..*" IEnrollmentObserver : subscribed
    IEnrollmentObserver <|.. StudentNotifier
    IEnrollmentObserver <|.. AuditLog
    IEnrollmentObserver <|.. RevenueTracker
    Enrollment --> IEnrollmentEvents : publishes to
    EnrollmentEvents ..> EnrollmentStatusChange
    StudentNotifier ..> INotificationFactory : e-mail (MimeKit Adapter) or SMS
```

**Code** — [`Services/Observers/EnrollmentEvents.cs`](src/DanceSchool.App/Services/Observers/EnrollmentEvents.cs),
[`Services/Observers/RevenueTracker.cs`](src/DanceSchool.App/Services/Observers/RevenueTracker.cs)

```csharp
public void Subscribe(IEnrollmentObserver observer)
{
    if (!_observers.Contains(observer))
        _observers.Add(observer);
}

public void Unsubscribe(IEnrollmentObserver observer) => _observers.Remove(observer);

public void Publish(EnrollmentStatusChange change)
{
    // A copy, so an observer may unsubscribe while being notified.
    foreach (var observer in _observers.ToArray())
    {
        try { observer.OnStatusChanged(change); }
        catch (Exception ex) { _errors.WriteLine($"    [WARN] {observer.GetType().Name} failed: {ex.Message}"); }
    }
}

// RevenueTracker: one observer, one concern
public void OnStatusChanged(EnrollmentStatusChange change)
{
    var amount = (change.From, change.To) switch
    {
        (EnrollmentStatus.PendingPayment, EnrollmentStatus.Active) => change.Enrollment.FinalPrice,
        (EnrollmentStatus.Active, EnrollmentStatus.PendingPayment) => -change.Enrollment.FinalPrice,
        _ => 0m
    };
    ...
}
```

The subject loops over interfaces it does not know, so a new reaction (e.g. a statistics observer) is a new class and
one `Subscribe` call. Observers only read the event and never change an enrollment, so a notification can't start
another transition and loop. The state has already changed when observers run, so a failing observer (e.g. the
outbox is not writable) is reported and skipped: it must not undo the change or keep the other observers from hearing it.

**Unit tests** — [`EnrollmentObserverTests.cs`](tests/DanceSchool.Tests/EnrollmentObserverTests.cs),
[`FrontDeskConsoleTests.cs`](tests/DanceSchool.Tests/FrontDeskConsoleTests.cs)

| Test | What it proves |
|---|---|
| `All_subscribed_observers_are_notified_unsubscribed_ones_are_not` | both observers get the payment; after `Unsubscribe` only the first gets the freeze |
| `Student_notifier_sends_the_new_status_through_its_channel` | the notifier writes the status with the channel's formatter and sends it to the right student |
| `Revenue_tracker_counts_payments_and_refunds` | +180 MDL on payment, back to 0 on refund |
| `Audit_log_records_every_transition` | the audit keeps one entry per transition, in order |
| `A_failing_observer_does_not_stop_the_others_or_the_state_change` | an observer that throws is reported; the state change stands and the next observer is still notified |
| `An_observer_can_unsubscribe_while_being_notified` | unsubscribing inside `OnStatusChanged` does not break the notify loop |
| `FrontDeskConsoleTests.Observers_are_switched_off_and_on_from_the_console` | `off notify` stops messages, `on notify` brings them back, driven by typed input |

---

## 5. Test log

```
$ dotnet test --logger "console;verbosity=normal"
  Passed DanceSchool.Tests.EnrollmentStateTests.Valid_transitions_move_through_the_lifecycle [10 ms]
  Passed DanceSchool.Tests.EnrollmentStateTests.Forbidden_actions_are_rejected_and_leave_the_state_unchanged [< 1 ms]
  Passed DanceSchool.Tests.EnrollmentStateTests.Last_class_of_the_plan_moves_the_enrollment_to_used_up [1 ms]
  Passed DanceSchool.Tests.EnrollmentStateTests.Refund_is_only_possible_before_the_first_class [< 1 ms]
  Passed DanceSchool.Tests.EnrollmentStateTests.Cancelled_is_final_and_gives_the_spots_back [< 1 ms]
  Passed DanceSchool.Tests.EnrollmentStateTests.A_frozen_enrollment_can_be_cancelled_and_gives_the_spots_back [< 1 ms]
  Passed DanceSchool.Tests.FrontDeskInvokerTests.Executing_and_undoing_a_command_restores_the_original_state [< 1 ms]
  Passed DanceSchool.Tests.FrontDeskInvokerTests.Freeze_and_resume_undo_each_other [< 1 ms]
  Passed DanceSchool.Tests.FrontDeskInvokerTests.Commands_are_undone_in_reverse_order [6 ms]
  Passed DanceSchool.Tests.FrontDeskInvokerTests.A_failed_command_is_not_recorded [1 ms]
  Passed DanceSchool.Tests.FrontDeskInvokerTests.A_final_command_clears_the_undo_history [< 1 ms]
  Passed DanceSchool.Tests.EnrollmentObserverTests.All_subscribed_observers_are_notified_unsubscribed_ones_are_not [5 ms]
  Passed DanceSchool.Tests.EnrollmentObserverTests.Student_notifier_sends_the_new_status_through_its_channel [4 ms]
  Passed DanceSchool.Tests.EnrollmentObserverTests.Audit_log_records_every_transition [< 1 ms]
  Passed DanceSchool.Tests.EnrollmentObserverTests.A_failing_observer_does_not_stop_the_others_or_the_state_change [< 1 ms]
  Passed DanceSchool.Tests.EnrollmentObserverTests.Revenue_tracker_counts_payments_and_refunds [< 1 ms]
  Passed DanceSchool.Tests.EnrollmentObserverTests.An_observer_can_unsubscribe_while_being_notified [< 1 ms]
  Passed DanceSchool.Tests.FrontDeskConsoleTests.Typed_requests_are_executed_and_can_be_undone [< 1 ms]
  Passed DanceSchool.Tests.FrontDeskConsoleTests.Observers_are_switched_off_and_on_from_the_console [< 1 ms]
  Passed DanceSchool.Tests.FrontDeskConsoleTests.Bad_input_is_reported_without_stopping_the_desk [5 ms]
  Passed DanceSchool.Tests.FrontDeskConsoleTests.Typed_class_counts_must_be_within_the_limit [< 1 ms]
  ... (43 more: Lab 1-3 tests and enrollment tests)

Test Run Successful.
Total tests: 62
     Passed: 62
```

---

## 6. The other behavioral patterns

- **Strategy** — interchangeable algorithms behind one interface, chosen at runtime. Our `IDiscountPolicy`
  implementations given to `PriceCalculator` (Lab 1) are already strategies.
- **Chain of Responsibility** — a request passes along handlers until one handles it, e.g. a support request
  going receptionist → manager → owner, or check-in validators. Our check-in rules are already decided by the state.
- **Iterator** — traverses a collection without exposing its structure. A depth-first iterator over the Composite
  course tree would fit if clients needed the leaves in a special order; C# `IEnumerable`/`yield` covers our needs.
- **Mediator** — colleagues talk through a central object instead of to each other (e.g. a booking form whose
  fields enable each other). There are no interacting UI components in a console application.
- **Memento** — saves an object's state so it can be restored without exposing its internals. It could implement
  undo, but restoring a snapshot would skip the state machine and the booked spots; inverse commands keep the rules.
- **Template Method** — a fixed algorithm skeleton in a base class with steps overridden by subclasses (e.g.
  `ReportTemplate.Print()` = header, rows, footer for different reports).
- **Visitor** — new operations over a stable object structure via double dispatch (`Accept`/`Visit`). It fits the
  Composite schedule (price, export to iCal, instructor hours over classes and courses); we have only one report today.
- **Interpreter** (good to know) — a grammar for a small language. `SubscriptionParser` reads a tiny language
  (`pass:2 +locker +extra:2`), but a dictionary lookup is enough; a full expression tree would be overkill.

## 7. Conclusions

- **State** removed every status check from `Enrollment`. The hardest part was deciding *where undo goes*: undoing a
  check-in on a used-up enrollment must return it to Active, so the inverse operations had to become state
  transitions too (`UndoCheckIn`, `RefundPayment`) instead of raw field changes.
- **Command** made undo simple once every command had a real inverse in the receiver. Not every action has one:
  a cancellation frees spots that may be taken at once, so we made it final and clear the undo stack, rather than
  pretend it can be reversed.
- **Observer** made reactions pluggable at runtime: the same transition produces SMS or e-mail depending on who is
  subscribed. We had to make sure observers never modify enrollments, otherwise a notification could trigger another
  transition and loop.
- The three patterns cooperate naturally: Command decides *what* the user asked for, State decides *whether and how*
  it happens, Observer decides *who hears about it*.

**Known limitations (deliberate simplifications).**
- A check-in is counted against the plan, not tied to a specific class, as in Labs 1–3: checking in twice at the same
  class uses two classes of the plan. A real system would record which classes were attended.
- The enrollment confirmation is sent by `EnrollmentService` through its own channel (e-mail), not through the
  observers, so `off email` / `on sms` affect status messages only. Creating an enrollment is not a state transition,
  so the audit log starts at the first transition (e.g. PendingPayment → Active).
- `RevenueTracker` counts only the payments it sees: switching it off, taking a payment and switching it back on
  before a refund makes its total wrong. In a real system revenue would be computed from stored payments.
- What we would design differently: `EnrollmentStatus` is an enum, so adding a new state class also means adding an
  enum value; observers could instead receive the state objects. Commands keep a reference to the enrollment they
  changed; a persistent system would store ids and reload the enrollment before undo.
