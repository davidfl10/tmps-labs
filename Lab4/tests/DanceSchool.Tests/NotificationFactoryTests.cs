using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Infrastructure.Notifications.Email;
using DanceSchool.App.Infrastructure.Notifications.Sms;
using DanceSchool.App.Services.Observers;

namespace DanceSchool.Tests;

public class NotificationFactoryTests
{
    private static readonly Student Ana = new(1, "Ana", "Popescu", "ana@mail.md", "+373 69 111 111");

    private static Enrollment EnrollmentIn(string className) => new(
        Ana,
        new DanceClass(1, className, DanceStyle.Salsa, new Instructor(1, "Elena", "Moraru", DanceStyle.Salsa),
            new DateTime(2026, 10, 19, 18, 0, 0), capacity: 10),
        new PerClassPass(10), 688.50m, DateTime.Now, new EnrollmentEvents());

    // Client code: knows only the abstract factory, so the sender and formatter always match.
    private static void SendConfirmation(INotificationFactory factory, Enrollment enrollment) =>
        factory.CreateSender().Send(enrollment.Student, factory.CreateFormatter().EnrollmentConfirmed(enrollment));

    [Fact]
    public void Email_family_sends_full_message_to_the_email_address()
    {
        var output = new StringWriter();
        var factory = new EmailNotificationFactory(output);

        SendConfirmation(factory, EnrollmentIn("Salsa Beginners"));

        Assert.StartsWith("    [EMAIL -> ana@mail.md] Dear Ana,", output.ToString());
        Assert.Contains("Plan: 10-class pass. Price: 688.50 MDL.", output.ToString());
    }

    [Fact]
    public void Sms_family_sends_short_message_to_the_phone()
    {
        var output = new StringWriter();
        var factory = new SmsNotificationFactory(output);

        SendConfirmation(factory, EnrollmentIn("Salsa Beginners"));

        Assert.Equal("    [SMS -> +373 69 111 111] Enrolled: Salsa Beginners, Mon 19.10 18:00. Pay 688.50 MDL.",
            output.ToString().TrimEnd());
    }

    [Fact]
    public void Sms_formatter_never_exceeds_one_message()
    {
        var formatter = new SmsNotificationFactory(TextWriter.Null).CreateFormatter();
        var enrollment = EnrollmentIn(new string('X', 300));

        Assert.True(formatter.EnrollmentConfirmed(enrollment).Length <= 160);
        Assert.EndsWith("...", formatter.StatusChanged(enrollment));
    }

    [Fact]
    public void Email_formatter_keeps_long_messages_whole()
    {
        var formatter = new EmailNotificationFactory(TextWriter.Null).CreateFormatter();

        Assert.True(formatter.EnrollmentConfirmed(EnrollmentIn(new string('X', 300))).Length > 300);
    }
}
