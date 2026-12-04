namespace DanceSchool.App.Services.FrontDesk;

/// <summary>Command - Command interface: one front-desk request turned into an object the desk can run and keep.</summary>
public interface ICommand
{
    /// <summary>What the command does, as shown in the history.</summary>
    string Description { get; }

    void Execute();
}
