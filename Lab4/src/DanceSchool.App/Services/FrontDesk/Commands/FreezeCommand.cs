using DanceSchool.App.Domain;

namespace DanceSchool.App.Services.FrontDesk.Commands;

/// <summary>Concrete command. Receiver: the <see cref="Enrollment"/>. Undo resumes it.</summary>
public class FreezeCommand(Enrollment enrollment) : IUndoableCommand
{
    public string Description => $"freeze of {enrollment.Student.FullName} in '{enrollment.Booking.Name}'";

    public void Execute() => enrollment.Freeze();
    public void Undo() => enrollment.Resume();
}
