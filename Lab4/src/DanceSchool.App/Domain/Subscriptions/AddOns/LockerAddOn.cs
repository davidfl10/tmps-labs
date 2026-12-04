namespace DanceSchool.App.Domain.Subscriptions.AddOns;

/// <summary>Concrete decorator: a personal locker for the period of the plan.</summary>
public class LockerAddOn(ISubscription inner) : SubscriptionAddOn(inner)
{
    public const decimal Price = 60m;

    protected override string AddOnName => "locker";
    protected override decimal AddOnPrice => Price;
}
