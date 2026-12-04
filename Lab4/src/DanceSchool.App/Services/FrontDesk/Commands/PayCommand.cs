using DanceSchool.App.Domain;

namespace DanceSchool.App.Services.FrontDesk.Commands;

/// <summary>Concrete command. Receiver: the <see cref="Enrollment"/>. Undo refunds the payment.</summary>
public class PayCommand(Enrollment enrollment) : IUndoableCommand
{
    public string Description => $"payment of {enrollment.FinalPrice:0.00} MDL by {enrollment.Student.FullName}";

    public void Execute() => enrollment.Pay();
    public void Undo() => enrollment.RefundPayment();
}
