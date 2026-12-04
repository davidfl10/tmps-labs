using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Domain.Subscriptions.AddOns;

namespace DanceSchool.App.Services.Pricing;

/// <summary>
/// 10% off a pass of 10+ classes. A pass may be wrapped in add-on decorators, so the check looks at the plan
/// inside them (<see cref="SubscriptionAddOn.Plan"/>), and counts the classes of the whole decorated plan
/// (<see cref="ISubscription.IncludedClasses"/>), so a pass made large by extra classes is discounted as well.
/// </summary>
public class LargePassDiscount : IDiscountPolicy
{
    private const int MinClasses = 10;
    private const decimal Rate = 0.10m;

    public string Description => $"10% off passes of {MinClasses}+ classes";

    public decimal Apply(decimal currentPrice, Student student, ISubscription subscription)
    {
        var plan = subscription is SubscriptionAddOn addOn ? addOn.Plan : subscription;
        return plan is PerClassPass && subscription.IncludedClasses >= MinClasses ? currentPrice * (1 - Rate) : currentPrice;
    }
}
