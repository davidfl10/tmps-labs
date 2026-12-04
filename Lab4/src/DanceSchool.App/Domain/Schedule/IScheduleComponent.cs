namespace DanceSchool.App.Domain.Schedule;

/// <summary>
/// Composite - Component: anything a student can book. A single <see cref="DanceClass"/> (leaf) and a
/// <see cref="Course"/> made of classes or other courses (composite) are used through this one interface,
/// so the enrollment code never checks which of the two it got.
/// </summary>
public interface IScheduleComponent
{
    string Name { get; }

    /// <summary>Start of the first class.</summary>
    DateTime StartsAt { get; }

    /// <summary>How many single classes a booking of this component includes.</summary>
    int ClassCount { get; }

    /// <summary>How many more students can book the whole component.</summary>
    int FreeSpots { get; }

    /// <summary>Direct parts. Empty for a leaf, so a tree can be walked without type checks.</summary>
    IReadOnlyList<IScheduleComponent> Children { get; }

    /// <summary>Ids of the single classes this component books.</summary>
    IEnumerable<int> ClassIds { get; }

    /// <summary>Whether the class with this id is this component or one of its parts.</summary>
    bool Includes(int classId);

    void AddStudent(int studentId);
    void RemoveStudent(int studentId);
}
