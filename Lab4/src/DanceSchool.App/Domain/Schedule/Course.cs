namespace DanceSchool.App.Domain.Schedule;

/// <summary>
/// Composite - Composite: a course or program sold as one booking ("Salsa Beginners - 2 weeks",
/// "Latin Mix" = a salsa course + a bachata course). Every operation is answered by delegating to the parts.
/// </summary>
public class Course : IScheduleComponent
{
    private readonly List<IScheduleComponent> _children = [];

    public Course(string name, params IEnumerable<IScheduleComponent> parts)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A course needs a name.", nameof(name));

        Name = name;
        foreach (var part in parts)
            Add(part);

        if (_children.Count == 0)
            throw new ArgumentException("A course needs at least one class.", nameof(parts));
    }

    public string Name { get; }
    public IReadOnlyList<IScheduleComponent> Children => _children;

    public DateTime StartsAt => _children.Min(c => c.StartsAt);
    public int ClassCount => _children.Sum(c => c.ClassCount);

    /// <summary>A course can take only as many students as its fullest part.</summary>
    public int FreeSpots => _children.Min(c => c.FreeSpots);

    public IEnumerable<int> ClassIds => _children.SelectMany(c => c.ClassIds);
    public bool Includes(int classId) => _children.Any(c => c.Includes(classId));

    public void Add(IScheduleComponent part)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (Contains(part, this))
            throw new InvalidOperationException($"Adding '{part.Name}' to '{Name}' would put the course inside itself.");
        var repeated = part.ClassIds.Where(Includes).ToList();
        if (repeated.Count > 0)
            throw new InvalidOperationException($"Class #{repeated[0]} is already part of '{Name}'.");

        _children.Add(part);
    }

    /// <summary>All or nothing: if one part rejects the student, the parts already booked are released again.</summary>
    public void AddStudent(int studentId)
    {
        var booked = new List<IScheduleComponent>();
        try
        {
            foreach (var child in _children)
            {
                child.AddStudent(studentId);
                booked.Add(child);
            }
        }
        catch
        {
            foreach (var child in booked)
                child.RemoveStudent(studentId);
            throw;
        }
    }

    public void RemoveStudent(int studentId)
    {
        foreach (var child in _children)
            child.RemoveStudent(studentId);
    }

    private static bool Contains(IScheduleComponent root, IScheduleComponent target) =>
        ReferenceEquals(root, target) || root.Children.Any(child => Contains(child, target));
}
