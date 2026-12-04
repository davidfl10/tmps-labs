using System.Globalization;
using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;

namespace DanceSchool.App.Infrastructure.Notifications.Email;

/// <summary>
/// E-mail has no length limit: full, polite sentences with every detail.
/// Dates and prices are always written the same way, whatever the locale of the machine that sends them.
/// </summary>
internal class EmailMessageFormatter : IMessageFormatter
{
    public string EnrollmentConfirmed(Enrollment enrollment) => string.Create(CultureInfo.InvariantCulture,
        $"Dear {enrollment.Student.FirstName}, you are enrolled in '{enrollment.Booking.Name}' ({When(enrollment)}). " +
        $"Plan: {enrollment.Subscription.Name}. Price: {enrollment.FinalPrice:0.00} MDL.");

    public string SubscriptionUsedUp(Enrollment enrollment) =>
        $"Dear {enrollment.Student.FirstName}, your {enrollment.Subscription.Name} for " +
        $"'{enrollment.Booking.Name}' is used up. Renew it to keep dancing!";

    private static string When(Enrollment enrollment)
    {
        var booking = enrollment.Booking;
        var first = string.Create(CultureInfo.InvariantCulture, $"{booking.StartsAt:ddd dd MMM, HH:mm}");
        return booking.ClassCount == 1 ? first : $"{booking.ClassCount} classes, first on {first}";
    }
}
