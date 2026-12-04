namespace DanceSchool.App.Services.FrontDesk;

/// <summary>
/// Command - Invoker: runs every front-desk request and keeps the undoable ones, so the receptionist can take back
/// the latest mistakes in reverse order. It knows commands only through <see cref="ICommand"/>.
/// </summary>
public class FrontDeskInvoker
{
    private readonly Stack<IUndoableCommand> _undoStack = new();
    private readonly List<string> _history = [];

    public IReadOnlyList<string> History => _history;
    public bool CanUndo => _undoStack.Count > 0;

    public void Execute(ICommand command)
    {
        command.Execute(); // if it throws, nothing is recorded

        _history.Add(command.Description);
        if (command is IUndoableCommand undoable)
            _undoStack.Push(undoable);
        else
            _undoStack.Clear(); // a final action: older commands can no longer be undone safely
    }

    /// <returns>The description of the undone command, or <c>null</c> when there is nothing to undo.</returns>
    public string? Undo()
    {
        if (!_undoStack.TryPeek(out var command))
            return null;

        command.Undo(); // if it throws, the command stays on the stack
        _undoStack.Pop();
        _history.Add($"undo: {command.Description}");
        return command.Description;
    }
}
