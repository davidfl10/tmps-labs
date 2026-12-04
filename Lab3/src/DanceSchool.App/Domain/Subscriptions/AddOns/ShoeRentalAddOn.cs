namespace DanceSchool.App.Domain.Subscriptions.AddOns;

/// <summary>Concrete decorator: dance shoes rented for every class of the plan.</summary>
public class ShoeRentalAddOn(ISubscription inner) : SubscriptionAddOn(inner)
{
    public const decimal Price = 40m;

    protected override string AddOnName => "shoe rental";
    protected override decimal AddOnPrice => Price;
}
