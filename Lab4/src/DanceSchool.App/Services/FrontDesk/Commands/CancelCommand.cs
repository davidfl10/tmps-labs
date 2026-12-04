using DanceSchool.App.Domain;

namespace DanceSchool.App.Services.FrontDesk.Commands;

/// <summary>Concrete command with a final effect: the freed spots may be taken at once, so it is not undoable.</summary>
public class CancelCommand(Enrollment enrollment) : ICommand
{
    public string Description => $"cancellation of {enrollment.Student.FullName} in '{enrollment.Booking.Name}'";

    public void Execute() => enrollment.Cancel();
}
