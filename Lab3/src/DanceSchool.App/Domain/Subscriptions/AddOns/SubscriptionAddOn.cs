namespace DanceSchool.App.Domain.Subscriptions.AddOns;

/// <summary>
/// Decorator - base decorator: an extra sold together with a plan. It wraps any <see cref="ISubscription"/>
/// (a plan or another add-on) and forwards every member to it; a concrete add-on changes only what it adds.
/// Add-ons can therefore be stacked at runtime in any combination, without a subclass per combination.
/// </summary>
public abstract class SubscriptionAddOn : ISubscription
{
    protected SubscriptionAddOn(ISubscription inner)
    {
        Inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    protected ISubscription Inner { get; }

    /// <summary>The plan at the center of the add-ons, e.g. the pass inside "pass + locker + shoe rental".</summary>
    public ISubscription Plan => Inner is SubscriptionAddOn addOn ? addOn.Plan : Inner;

    /// <summary>Short name shown after the plan, e.g. "locker".</summary>
    protected abstract string AddOnName { get; }

    protected abstract decimal AddOnPrice { get; }

    public string Name => $"{Inner.Name} + {AddOnName}";
    public decimal BasePrice => Inner.BasePrice + AddOnPrice;
    public virtual int? IncludedClasses => Inner.IncludedClasses;
    public virtual bool CanAttend(int classesAlreadyAttended) => Inner.CanAttend(classesAlreadyAttended);
}
