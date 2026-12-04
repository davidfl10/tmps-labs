using System.Globalization;
using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;
using DanceSchool.App.Domain.States;

namespace DanceSchool.App.Infrastructure.Notifications.Sms;

/// <summary>SMS is short and plain: only the essentials, never longer than one message.</summary>
internal class SmsMessageFormatter : IMessageFormatter
{
    public const int MaxLength = 160;

    public string EnrollmentConfirmed(Enrollment enrollment) => Fit(string.Create(CultureInfo.InvariantCulture,
        $"Enrolled: {enrollment.Booking.Name}{Count(enrollment)}, {enrollment.Booking.StartsAt:ddd dd.MM HH:mm}. " +
        $"Pay {enrollment.FinalPrice:0.00} MDL."));

    public string StatusChanged(Enrollment enrollment) =>
        Fit($"{enrollment.Booking.Name}: " + enrollment.Status switch
        {
            EnrollmentStatus.PendingPayment => string.Create(CultureInfo.InvariantCulture,
                $"waiting for payment, {enrollment.FinalPrice:0.00} MDL."),
            EnrollmentStatus.Active => "active. See you in class!",
            EnrollmentStatus.Frozen => "frozen. Classes kept.",
            EnrollmentStatus.UsedUp => $"your {enrollment.Subscription.Name} is used up. Renew to keep dancing!",
            EnrollmentStatus.Cancelled => "cancelled.",
            _ => $"now {enrollment.Status}."
        });

    private static string Count(Enrollment enrollment) =>
        enrollment.Booking.ClassCount == 1 ? "" : $" ({enrollment.Booking.ClassCount} classes)";

    private static string Fit(string text) =>
        text.Length <= MaxLength ? text : text[..(MaxLength - 3)] + "...";
}
