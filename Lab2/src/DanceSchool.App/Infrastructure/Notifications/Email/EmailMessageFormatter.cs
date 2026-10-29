using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;

namespace DanceSchool.App.Infrastructure.Notifications.Email;

/// <summary>E-mail has no length limit: full, polite sentences with every detail.</summary>
internal class EmailMessageFormatter : IMessageFormatter
{
    public string EnrollmentConfirmed(Enrollment enrollment) =>
        $"Dear {enrollment.Student.FirstName}, you are enrolled in '{enrollment.DanceClass.Name}' " +
        $"({enrollment.DanceClass.StartsAt:ddd dd MMM, HH:mm}). " +
        $"Plan: {enrollment.Subscription.Name}. Price: {enrollment.FinalPrice:0.00} MDL.";

    public string SubscriptionUsedUp(Enrollment enrollment) =>
        $"Dear {enrollment.Student.FirstName}, your {enrollment.Subscription.Name} for " +
        $"'{enrollment.DanceClass.Name}' is used up. Renew it to keep dancing!";
}
