namespace DanceSchool.App.Domain.Builders;

/// <summary>
/// Builder: assembles a <see cref="DanceClass"/> step by step with named methods instead of a
/// six-argument constructor. Optional parts get defaults and required parts are checked once, in <see cref="Build"/>.
/// </summary>
public class DanceClassBuilder
{
    public const int DefaultCapacity = 12;

    private int _id;
    private string? _name;
    private DanceStyle? _style;
    private Instructor? _instructor;
    private DateTime? _startsAt;
    private int _capacity = DefaultCapacity;

    /// <summary>Optional: templates that are only cloned do not need a real id.</summary>
    public DanceClassBuilder WithId(int id)
    {
        _id = id;
        return this;
    }

    public DanceClassBuilder Named(string name)
    {
        _name = name;
        return this;
    }

    /// <summary>Optional: defaults to the instructor's specialty.</summary>
    public DanceClassBuilder OfStyle(DanceStyle style)
    {
        _style = style;
        return this;
    }

    public DanceClassBuilder TaughtBy(Instructor instructor)
    {
        _instructor = instructor;
        return this;
    }

    public DanceClassBuilder StartingAt(DateTime startsAt)
    {
        _startsAt = startsAt;
        return this;
    }

    /// <summary>Optional: defaults to <see cref="DefaultCapacity"/>.</summary>
    public DanceClassBuilder WithCapacity(int capacity)
    {
        _capacity = capacity;
        return this;
    }

    public DanceClass Build()
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(_name)) missing.Add("name");
        if (_instructor is null) missing.Add("instructor");
        if (_startsAt is null) missing.Add("start time");
        if (missing.Count > 0)
            throw new InvalidOperationException($"Cannot build a dance class, missing: {string.Join(", ", missing)}.");

        return new DanceClass(_id, _name!, _style ?? _instructor!.Specialty, _instructor!, _startsAt!.Value, _capacity);
    }
}
