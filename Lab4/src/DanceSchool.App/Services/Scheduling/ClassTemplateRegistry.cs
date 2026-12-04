using DanceSchool.App.Domain;

namespace DanceSchool.App.Services.Scheduling;

/// <summary>
/// Prototype registry: keeps preconfigured class templates and creates every weekly occurrence by cloning one,
/// so name, style, instructor and capacity are specified only once. The templates themselves are never handed out,
/// so nobody can enroll students into a template by mistake.
/// </summary>
public class ClassTemplateRegistry
{
    private readonly Dictionary<string, DanceClass> _templates = [];

    public void Register(string key, DanceClass template)
    {
        if (!_templates.TryAdd(key, template))
            throw new InvalidOperationException($"A class template '{key}' already exists.");
    }

    /// <summary>A new occurrence of the template, <paramref name="weeksAhead"/> weeks after its first date.</summary>
    public DanceClass CreateForWeek(string key, int id, int weeksAhead)
    {
        var template = _templates.GetValueOrDefault(key)
            ?? throw new KeyNotFoundException($"There is no class template '{key}'.");

        return template.CloneAs(id, template.StartsAt.AddDays(7 * weeksAhead));
    }
}
