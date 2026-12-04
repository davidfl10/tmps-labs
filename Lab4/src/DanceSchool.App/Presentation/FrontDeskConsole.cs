using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Events;
using DanceSchool.App.Services.FrontDesk;

namespace DanceSchool.App.Presentation;

/// <summary>
/// The receptionist's console. Every typed request becomes an <see cref="ICommand"/> run by the
/// <see cref="FrontDeskInvoker"/>; <c>on</c>/<c>off</c> subscribe and unsubscribe observers while the program runs.
/// New verbs are registered from outside with <see cref="AddCommand"/>, so this class never changes for them.
/// </summary>
public class FrontDeskConsole
{
    private readonly Dictionary<string, (string Usage, Func<string[], ICommand> Create)> _commands = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, IEnrollmentObserver> _observers = new(StringComparer.OrdinalIgnoreCase);
    private readonly FrontDeskInvoker _desk;
    private readonly IEnrollmentEvents _events;
    private readonly TextWriter _output;

    public FrontDeskConsole(FrontDeskInvoker desk, IEnrollmentEvents events, TextWriter output)
    {
        _desk = desk;
        _events = events;
        _output = output;
    }

    public void AddCommand(string verb, string usage, Func<string[], ICommand> create) => _commands[verb] = (usage, create);

    /// <summary>Makes an observer switchable by name with <c>on &lt;name&gt;</c> / <c>off &lt;name&gt;</c>.</summary>
    public void AddObserver(string name, IEnrollmentObserver observer) => _observers[name] = observer;

    /// <summary>Reads requests until <c>exit</c> or the end of the input.</summary>
    public void Run(TextReader input)
    {
        while (true)
        {
            _output.Write("> ");
            var line = input.ReadLine();
            if (line is null || line.Trim() is "exit" or "quit")
                return;

            Handle(line);
        }
    }

    public void Handle(string line, bool echo = false)
    {
        if (echo)
            _output.WriteLine($"> {line}");

        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
            return;

        try
        {
            Dispatch(words[0], words[1..]);
        }
        catch (Exception ex) when (ex is EnrollmentException or ArgumentException or InvalidOperationException)
        {
            _output.WriteLine($"  ERROR {ex.Message}");
        }
    }

    private void Dispatch(string verb, string[] args)
    {
        switch (verb.ToLowerInvariant())
        {
            case "help":
                PrintHelp();
                break;
            case "undo":
                var undone = _desk.Undo();
                _output.WriteLine(undone is null ? "  Nothing to undo." : $"  Undone: {undone}");
                break;
            case "history":
                foreach (var entry in _desk.History)
                    _output.WriteLine($"  - {entry}");
                break;
            case "on" or "off":
                Switch(verb.ToLowerInvariant() == "on", args);
                break;
            default:
                if (!_commands.TryGetValue(verb, out var command))
                    throw new ArgumentException($"Unknown request '{verb}'. Type 'help'.");

                var created = command.Create(args);
                _desk.Execute(created);
                _output.WriteLine($"  OK    {created.Description}");
                break;
        }
    }

    private void Switch(bool on, string[] args)
    {
        var name = args.FirstOrDefault() ?? throw new ArgumentException($"Use: {(on ? "on" : "off")} <{string.Join("|", _observers.Keys)}>");
        if (!_observers.TryGetValue(name, out var observer))
            throw new ArgumentException($"Unknown observer '{name}'. Known: {string.Join(", ", _observers.Keys)}.");

        if (on)
            _events.Subscribe(observer);
        else
            _events.Unsubscribe(observer);
        _output.WriteLine($"  {name} notifications {(on ? "subscribed" : "unsubscribed")}");
    }

    private void PrintHelp()
    {
        foreach (var (verb, (usage, _)) in _commands)
            _output.WriteLine($"  {verb,-8} {usage}");
        _output.WriteLine($"  {"undo",-8} take back the latest undoable request");
        _output.WriteLine($"  {"history",-8} list what was done");
        _output.WriteLine($"  {"on/off",-8} <{string.Join("|", _observers.Keys)}>  subscribe / unsubscribe an observer");
        _output.WriteLine($"  {"exit",-8} leave the front desk");
        _output.WriteLine($"  plans:   {SubscriptionParser.Syntax}");
    }
}
