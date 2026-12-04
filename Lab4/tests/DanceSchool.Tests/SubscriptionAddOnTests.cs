using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Domain.Subscriptions.AddOns;
using DanceSchool.App.Services.Pricing;

namespace DanceSchool.Tests;

public class SubscriptionAddOnTests
{
    [Fact]
    public void Each_add_on_adds_its_price_and_name_to_the_wrapped_plan()
    {
        ISubscription plan = new ShoeRentalAddOn(new LockerAddOn(new MonthlySubscription()));

        Assert.Equal(600m + LockerAddOn.Price + ShoeRentalAddOn.Price, plan.BasePrice);
        Assert.Equal("monthly subscription (8 classes) + locker + shoe rental", plan.Name);
        Assert.Equal(8, plan.IncludedClasses); // the rest is forwarded unchanged
    }

    [Fact]
    public void Add_ons_can_be_stacked_in_any_order_with_the_same_result()
    {
        ISubscription a = new ExtraClassesAddOn(new LockerAddOn(new ShoeRentalAddOn(new PerClassPass(4))), 2);
        ISubscription b = new ShoeRentalAddOn(new ExtraClassesAddOn(new LockerAddOn(new PerClassPass(4)), 2));

        Assert.Equal(a.BasePrice, b.BasePrice);
        Assert.Equal(a.IncludedClasses, b.IncludedClasses);
        Assert.Equal(Enumerable.Range(0, 8).Select(a.CanAttend), Enumerable.Range(0, 8).Select(b.CanAttend));
    }

    [Fact]
    public void Extra_classes_add_on_changes_how_many_classes_can_be_attended()
    {
        var plan = new ExtraClassesAddOn(new PerClassPass(2), classes: 2);

        Assert.True(plan.CanAttend(3));
        Assert.False(plan.CanAttend(4));
        Assert.Equal(4, plan.IncludedClasses);
        Assert.Null(new ExtraClassesAddOn(new UnlimitedSubscription(), 2).IncludedClasses); // still unlimited
    }

    [Fact]
    public void Discounts_still_apply_to_a_plan_wrapped_in_add_ons()
    {
        var student = new Student(1, "Ana", "Popescu", "ana@mail.md", "+373 1", HasStudentCard: true);
        var calculator = new PriceCalculator([new StudentCardDiscount(), new LargePassDiscount()]);

        // (900 + 60) -15% = 816 -10% = 734.40
        Assert.Equal(734.40m, calculator.Calculate(student, new LockerAddOn(new PerClassPass(10))));
    }

    [Fact]
    public void Large_plan_discount_applies_to_passes_only_even_when_extra_classes_make_a_plan_large()
    {
        var student = new Student(2, "Ion", "Rusu", "ion@mail.md", "+373 2");
        var calculator = new PriceCalculator([new LargePassDiscount()]);

        // a pass of 8 classes + 2 extra = 10 classes: (720 + 140) -10% = 774
        Assert.Equal(774m, calculator.Calculate(student, new ExtraClassesAddOn(new PerClassPass(8), classes: 2)));
        // a monthly plan stays at full price: 600 + 140
        Assert.Equal(740m, calculator.Calculate(student, new ExtraClassesAddOn(new MonthlySubscription(), classes: 2)));
    }
}
