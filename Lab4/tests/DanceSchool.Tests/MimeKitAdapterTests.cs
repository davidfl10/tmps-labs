using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Infrastructure.Notifications.MimeKitEmail;
using DanceSchool.App.Infrastructure.Persistence;
using DanceSchool.App.Services;
using DanceSchool.App.Services.Observers;
using DanceSchool.App.Services.Pricing;
using MimeKit;

namespace DanceSchool.Tests;

public sealed class MimeKitAdapterTests : IDisposable
{
    private static readonly Student Ana = new(1, "Ana", "Popescu", "ana@mail.md", "+373 1");

    private readonly string _outbox = Path.Combine(Path.GetTempPath(), "dance-outbox-" + Guid.NewGuid().ToString("N"));
    private readonly StringWriter _log = new();

    public void Dispose()
    {
        if (Directory.Exists(_outbox))
            Directory.Delete(_outbox, recursive: true);
    }

    private INotificationSender Sender() => new MimeKitEmailNotificationFactory(_outbox, _log).CreateSender();

    private MimeMessage[] SavedMessages() =>
        Directory.GetFiles(_outbox, "*.eml").Select(file => MimeMessage.Load(file)).ToArray();

    [Fact]
    public void Adapter_translates_our_call_into_a_mime_message()
    {
        Sender().Send(Ana, "Dear Ana, see you on Monday!");

        var email = Assert.Single(SavedMessages());
        var to = Assert.IsType<MailboxAddress>(Assert.Single(email.To));
        Assert.Equal(("Ana Popescu", "ana@mail.md"), (to.Name, to.Address));
        Assert.Equal(MimeKitEmailNotificationFactory.SchoolAddress, Assert.IsType<MailboxAddress>(Assert.Single(email.From)).Address);
        Assert.Equal(MimeKitEmailNotificationFactory.Subject, email.Subject);
        Assert.Equal("Dear Ana, see you on Monday!", email.TextBody?.TrimEnd());
    }

    [Fact]
    public void Every_call_produces_a_separate_email()
    {
        var sender = Sender();

        sender.Send(Ana, "first");
        sender.Send(Ana with { Email = "ana.work@mail.md" }, "second");

        Assert.Equal(["first", "second"], SavedMessages().Select(m => m.TextBody?.TrimEnd()).Order());
        Assert.Equal(2, _log.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public void Enrollment_service_sends_through_the_adapter_without_knowing_it()
    {
        var students = new InMemoryStudentRepository();
        var classes = new InMemoryDanceClassRepository();
        students.Add(Ana);
        classes.Add(new DanceClass(1, "Salsa", DanceStyle.Salsa, new Instructor(1, "Elena", "Moraru", DanceStyle.Salsa),
            new DateTime(2026, 10, 19, 18, 0, 0), capacity: 5));
        var service = new EnrollmentService(students, classes, new InMemoryEnrollmentRepository(),
            new PriceCalculator([]), new MimeKitEmailNotificationFactory(_outbox, _log), TimeProvider.System, new EnrollmentEvents());

        service.Enroll(1, 1, new MonthlySubscription());

        Assert.Contains("Price: 600.00 MDL.", Assert.Single(SavedMessages()).TextBody);
    }
}
