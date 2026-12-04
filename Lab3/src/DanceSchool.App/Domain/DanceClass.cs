using DanceSchool.App.Domain.Schedule;

namespace DanceSchool.App.Domain;

/// <summary>
/// A scheduled group class. It only guards its own invariants (capacity, no duplicates) - SRP.
/// Prototype: it can copy itself, so a configured class is a template for other occurrences.
/// Composite leaf: a single class can be booked on its own or as a part of a <see cref="Course"/>.
/// </summary>
public class DanceClass : IPrototype<DanceClass>, IScheduleComponent
{
    private readonly HashSet<int> _enrolledStudentIds = [];

    public DanceClass(int id, string name, DanceStyle style, Instructor instructor, DateTime startsAt, int capacity)
    {
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");

        Id = id;
        Name = name;
        Style = style;
        Instructor = instructor;
        StartsAt = startsAt;
        Capacity = capacity;
    }

    public int Id { get; }
    public string Name { get; }
    public DanceStyle Style { get; }
    public Instructor Instructor { get; }
    public DateTime StartsAt { get; }
    public int Capacity { get; }

    public IReadOnlyCollection<int> EnrolledStudentIds => _enrolledStudentIds;
    public int FreeSpots => Capacity - _enrolledStudentIds.Count;
    public bool IsFull => FreeSpots == 0;

    public int ClassCount => 1;
    public IReadOnlyList<IScheduleComponent> Children => [];
    public IEnumerable<int> ClassIds => [Id];
    public bool Includes(int classId) => Id == classId;

    public void AddStudent(int studentId)
    {
        if (IsFull)
            throw new EnrollmentException($"Class '{Name}' on {StartsAt:dd MMM} is full ({Capacity}/{Capacity}).");
        if (!_enrolledStudentIds.Add(studentId))
            throw new EnrollmentException($"Student #{studentId} is already enrolled in '{Name}' on {StartsAt:dd MMM}.");
    }

    public void RemoveStudent(int studentId)
    {
        if (!_enrolledStudentIds.Remove(studentId))
            throw new EnrollmentException($"Student #{studentId} is not enrolled in '{Name}' on {StartsAt:dd MMM}.");
    }

    /// <summary>
    /// Exact deep copy: the clone gets its own roster with the same students, so enrolling in one
    /// never changes the other. <see cref="Instructor"/> is an immutable record and is safely shared.
    /// </summary>
    public DanceClass Clone()
    {
        var copy = CloneAs(Id, StartsAt);
        copy._enrolledStudentIds.UnionWith(_enrolledStudentIds);
        return copy;
    }

    /// <summary>
    /// Copies the configuration (name, style, instructor, capacity) into another occurrence of the class,
    /// with its own id, date and an empty roster.
    /// </summary>
    public DanceClass CloneAs(int id, DateTime startsAt) =>
        new(id, Name, Style, Instructor, startsAt, Capacity);
}
