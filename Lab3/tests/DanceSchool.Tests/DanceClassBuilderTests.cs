using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Builders;

namespace DanceSchool.Tests;

public class DanceClassBuilderTests
{
    private static readonly Instructor Elena = new(1, "Elena", "Moraru", DanceStyle.Salsa);
    private static readonly DateTime Monday = new(2026, 10, 19, 18, 0, 0);

    [Fact]
    public void Builds_class_with_every_part_set()
    {
        var danceClass = new DanceClassBuilder()
            .WithId(7)
            .Named("Bachata Sensual")
            .OfStyle(DanceStyle.Bachata)
            .TaughtBy(Elena)
            .StartingAt(Monday)
            .WithCapacity(8)
            .Build();

        Assert.Equal(7, danceClass.Id);
        Assert.Equal("Bachata Sensual", danceClass.Name);
        Assert.Equal(DanceStyle.Bachata, danceClass.Style);
        Assert.Same(Elena, danceClass.Instructor);
        Assert.Equal(Monday, danceClass.StartsAt);
        Assert.Equal(8, danceClass.Capacity);
    }

    [Fact]
    public void Optional_parts_get_defaults()
    {
        var danceClass = new DanceClassBuilder().Named("Salsa").TaughtBy(Elena).StartingAt(Monday).Build();

        Assert.Equal(DanceStyle.Salsa, danceClass.Style); // instructor's specialty
        Assert.Equal(DanceClassBuilder.DefaultCapacity, danceClass.Capacity);
    }

    [Fact]
    public void Build_lists_every_missing_required_part()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => new DanceClassBuilder().Named("Salsa").Build());

        Assert.Contains("instructor", ex.Message);
        Assert.Contains("start time", ex.Message);
        Assert.DoesNotContain("name", ex.Message);
    }

    [Fact]
    public void Each_build_returns_a_new_class()
    {
        var builder = new DanceClassBuilder().Named("Salsa").TaughtBy(Elena).StartingAt(Monday);

        Assert.NotSame(builder.Build(), builder.Build());
    }
}
