namespace DanceSchool.App.Domain.States;

/// <summary>Name of a state, for reports and events. Behavior lives in the state classes, never in a switch on this enum.</summary>
public enum EnrollmentStatus
{
    PendingPayment,
    Active,
    Frozen,
    UsedUp,
    Cancelled
}
