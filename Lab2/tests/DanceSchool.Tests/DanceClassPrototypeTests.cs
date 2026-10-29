using DanceSchool.App.Domain;
using DanceSchool.App.Services.Scheduling;

namespace DanceSchool.Tests;

public class DanceClassPrototypeTests
{
    private static readonly Instructor Elena = new(1, "Elena", "Moraru", DanceStyle.Salsa);
    private static readonly DateTime Monday = new(2026, 10, 19, 18, 0, 0);

    private static DanceClass Salsa() => new(1, "Salsa", DanceStyle.Salsa, Elena, Monday, capacity: 3);

    [Fact]
    public void Clone_copies_configuration_and_roster()
    {
        var original = Salsa();
        original.AddStudent(1);

        var copy = original.Clone();

        Assert.NotSame(original, copy);
        Assert.Equal((original.Id, original.Name, original.StartsAt, original.Capacity), (copy.Id, copy.Name, copy.StartsAt, copy.Capacity));
        Assert.Equal([1], copy.EnrolledStudentIds);
        Assert.Same(original.Instructor, copy.Instructor); // immutable record: sharing it is safe
    }

    [Fact]
    public void Clone_is_deep_rosters_are_independent()
    {
        var original = Salsa();
        original.AddStudent(1);
        var copy = original.Clone();

        copy.AddStudent(2);
        original.AddStudent(3);

        Assert.Equal([1, 3], original.EnrolledStudentIds.Order());
        Assert.Equal([1, 2], copy.EnrolledStudentIds.Order());
    }

    [Fact]
    public void CloneAs_creates_a_new_occurrence_with_an_empty_roster()
    {
        var original = Salsa();
        original.AddStudent(1);

        var nextWeek = original.CloneAs(2, Monday.AddDays(7));

        Assert.Equal(2, nextWeek.Id);
        Assert.Equal(Monday.AddDays(7), nextWeek.StartsAt);
        Assert.Equal("Salsa", nextWeek.Name);
        Assert.Empty(nextWeek.EnrolledStudentIds);
    }

    [Fact]
    public void Registry_clones_template_for_the_requested_week()
    {
        var registry = new ClassTemplateRegistry();
        registry.Register("salsa", Salsa());

        var week0 = registry.CreateForWeek("salsa", 10, 0);
        var week2 = registry.CreateForWeek("salsa", 11, 2);

        Assert.Equal(Monday, week0.StartsAt);
        Assert.Equal(Monday.AddDays(14), week2.StartsAt);
        Assert.NotSame(week0, week2);
    }

    [Fact]
    public void Registry_rejects_unknown_and_duplicate_keys()
    {
        var registry = new ClassTemplateRegistry();
        registry.Register("salsa", Salsa());

        Assert.Throws<KeyNotFoundException>(() => registry.CreateForWeek("tango", 1, 0));
        Assert.Throws<InvalidOperationException>(() => registry.Register("salsa", Salsa()));
    }
}
