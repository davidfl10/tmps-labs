using DanceSchool.App.Domain.Events;
using DanceSchool.App.Domain.States;

namespace DanceSchool.App.Services.Observers;

/// <summary>Concrete observer: money comes in when a pending enrollment is paid and goes out when it is refunded.</summary>
public class RevenueTracker : IEnrollmentObserver
{
    private readonly TextWriter _output;

    public RevenueTracker(TextWriter output)
    {
        _output = output;
    }

    public decimal Collected { get; private set; }

    public void OnStatusChanged(EnrollmentStatusChange change)
    {
        var amount = (change.From, change.To) switch
        {
            (EnrollmentStatus.PendingPayment, EnrollmentStatus.Active) => change.Enrollment.FinalPrice,
            (EnrollmentStatus.Active, EnrollmentStatus.PendingPayment) => -change.Enrollment.FinalPrice,
            _ => 0m
        };
        if (amount == 0m)
            return;

        Collected += amount;
        _output.WriteLine($"    [REVENUE] {amount:+0.00;-0.00} MDL, collected {Collected:0.00} MDL");
    }
}
