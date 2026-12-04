using DanceSchool.App.Domain.Subscriptions;
using DanceSchool.App.Domain.Subscriptions.AddOns;

namespace DanceSchool.App.Presentation;

/// <summary>
/// Turns typed text such as <c>pass:10 +locker +extra:2</c> into a plan wrapped in add-on decorators (Lab 3),
/// so the combination is chosen at runtime. A new plan or add-on is one more entry in a table.
/// </summary>
public static class SubscriptionParser
{
    public const string Syntax = "monthly | unlimited | pass:N   [+locker] [+shoes] [+extra:N]";

    private static readonly Dictionary<string, Func<string?, ISubscription>> Plans = new(StringComparer.OrdinalIgnoreCase)
    {
        ["monthly"] = _ => new MonthlySubscription(),
        ["unlimited"] = _ => new UnlimitedSubscription(),
        ["pass"] = count => new PerClassPass(Number(count, "pass")),
    };

    private static readonly Dictionary<string, Func<ISubscription, string?, ISubscription>> AddOns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["locker"] = (plan, _) => new LockerAddOn(plan),
        ["shoes"] = (plan, _) => new ShoeRentalAddOn(plan),
        ["extra"] = (plan, count) => new ExtraClassesAddOn(plan, Number(count, "extra")),
    };

    public static ISubscription Parse(IReadOnlyList<string> tokens)
    {
        if (tokens.Count == 0)
            throw new ArgumentException($"Missing plan. Use: {Syntax}");

        var (planName, planArgument) = Split(tokens[0]);
        var subscription = Plans.TryGetValue(planName, out var createPlan)
            ? createPlan(planArgument)
            : throw new ArgumentException($"Unknown plan '{tokens[0]}'. Use: {Syntax}");

        foreach (var token in tokens.Skip(1))
        {
            var (addOnName, addOnArgument) = Split(token.TrimStart('+'));
            subscription = AddOns.TryGetValue(addOnName, out var wrap)
                ? wrap(subscription, addOnArgument)
                : throw new ArgumentException($"Unknown add-on '{token}'. Use: {Syntax}");
        }

        return subscription;
    }

    private static (string Name, string? Argument) Split(string token)
    {
        var parts = token.Split(':', 2);
        return (parts[0], parts.Length == 2 ? parts[1] : null);
    }

    /// <summary>The most classes one plan or add-on can be sold with.</summary>
    public const int MaxClasses = 100;

    private static int Number(string? text, string what) =>
        int.TryParse(text, out var number) && number is > 0 and <= MaxClasses
            ? number
            : throw new ArgumentException($"'{what}' needs a number from 1 to {MaxClasses}, e.g. {what}:4.");
}
