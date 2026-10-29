using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;

namespace DanceSchool.App.Infrastructure.Notifications.Sms;

/// <summary>SMS is short and plain: only the essentials, never longer than one message.</summary>
internal class SmsMessageFormatter : IMessageFormatter
{
    public const int MaxLength = 160;

    public string EnrollmentConfirmed(Enrollment enrollment) =>
        Fit($"Enrolled: {enrollment.DanceClass.Name}, {enrollment.DanceClass.StartsAt:ddd dd.MM HH:mm}. " +
            $"Pay {enrollment.FinalPrice:0.00} MDL.");

    public string SubscriptionUsedUp(Enrollment enrollment) =>
        Fit($"Your {enrollment.Subscription.Name} for {enrollment.DanceClass.Name} is used up. Renew to keep dancing!");

    private static string Fit(string text) =>
        text.Length <= MaxLength ? text : text[..(MaxLength - 3)] + "...";
}
