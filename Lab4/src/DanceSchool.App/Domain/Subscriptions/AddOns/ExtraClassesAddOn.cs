namespace DanceSchool.App.Domain.Subscriptions.AddOns;

/// <summary>
/// Concrete decorator that changes behavior, not only the price: the wrapped plan lets the student
/// attend <see cref="Classes"/> more classes, each cheaper than a class bought on a pass.
/// </summary>
public class ExtraClassesAddOn : SubscriptionAddOn
{
    public const decimal PricePerClass = 70m;

    public ExtraClassesAddOn(ISubscription inner, int classes) : base(inner)
    {
        if (classes <= 0)
            throw new ArgumentOutOfRangeException(nameof(classes), "Add at least one extra class.");

        Classes = classes;
    }

    public int Classes { get; }

    protected override string AddOnName => Classes == 1 ? "1 extra class" : $"{Classes} extra classes";
    protected override decimal AddOnPrice => Classes * PricePerClass;

    public override int? IncludedClasses => checked(Inner.IncludedClasses + Classes);

    /// <summary>The first <see cref="Classes"/> attended classes are paid by this add-on, the rest by the wrapped plan.</summary>
    public override bool CanAttend(int classesAlreadyAttended) =>
        Inner.CanAttend(Math.Max(0, classesAlreadyAttended - Classes));
}
