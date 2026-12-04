using DanceSchool.App.Domain;

namespace DanceSchool.App.Services.FrontDesk.Commands;

/// <summary>Concrete command. Receiver: the <see cref="Enrollment"/>. Undo freezes it again.</summary>
public class ResumeCommand(Enrollment enrollment) : IUndoableCommand
{
    public string Description => $"resume of {enrollment.Student.FullName} in '{enrollment.Booking.Name}'";

    public void Execute() => enrollment.Resume();
    public void Undo() => enrollment.Freeze();
}
