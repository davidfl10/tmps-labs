namespace DanceSchool.App.Domain.Subscriptions;

/// <summary>
/// OCP extension point: a new kind of subscription is a new class implementing this interface,
/// no existing class has to be modified.
/// Decorator - Component: plans and the add-ons wrapped around them share this interface.
/// </summary>
public interface ISubscription
{
    string Name { get; }
    decimal BasePrice { get; }

    /// <summary>Number of classes the plan includes, <c>null</c> when it is unlimited.</summary>
    int? IncludedClasses { get; }

    bool CanAttend(int classesAlreadyAttended);
}
