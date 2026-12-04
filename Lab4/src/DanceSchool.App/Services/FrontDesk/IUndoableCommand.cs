namespace DanceSchool.App.Services.FrontDesk;

/// <summary>A command whose effect can be taken back. Commands with a final effect (a cancellation) do not implement it.</summary>
public interface IUndoableCommand : ICommand
{
    void Undo();
}
