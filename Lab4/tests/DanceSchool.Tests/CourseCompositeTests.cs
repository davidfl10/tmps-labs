using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Schedule;

namespace DanceSchool.Tests;

public class CourseCompositeTests
{
    private static readonly Instructor Elena = new(1, "Elena", "Moraru", DanceStyle.Salsa);
    private static readonly DateTime Monday = new(2026, 10, 19, 18, 0, 0);

    private static DanceClass Class(int id, int daysLater = 0, int capacity = 10) =>
        new(id, $"Class {id}", DanceStyle.Salsa, Elena, Monday.AddDays(daysLater), capacity);

    // Client code that knows only the Component interface.
    private static (int Classes, int FreeSpots, DateTime StartsAt) Summary(IScheduleComponent booking) =>
        (booking.ClassCount, booking.FreeSpots, booking.StartsAt);

    [Fact]
    public void Leaf_and_course_are_used_through_the_same_interface()
    {
        IScheduleComponent single = Class(1, capacity: 5);
        IScheduleComponent course = new Course("Salsa - 2 weeks", Class(2, 7, capacity: 3), Class(3, 0, capacity: 8));

        Assert.Equal((1, 5, Monday), Summary(single));
        Assert.Equal((2, 3, Monday), Summary(course)); // free spots of the fullest class, start of the earliest
        Assert.Empty(single.Children);
        Assert.Equal(2, course.Children.Count);
    }

    [Fact]
    public void Nested_courses_answer_by_delegating_to_all_their_parts()
    {
        var salsa = new Course("Salsa", Class(1), Class(2, 7));
        var bachata = new Course("Bachata", Class(3, 1), Class(4, 8, capacity: 4));
        var program = new Course("Latin Mix", salsa, bachata);

        Assert.Equal(4, program.ClassCount);
        Assert.Equal(4, program.FreeSpots);
        Assert.True(program.Includes(4));
        Assert.False(program.Includes(5));
    }

    [Fact]
    public void Adding_a_student_to_a_course_books_every_class()
    {
        var first = Class(1);
        var second = Class(2, 7);
        IScheduleComponent program = new Course("Program", new Course("Inner", first), second);

        program.AddStudent(42);

        Assert.Contains(42, first.EnrolledStudentIds);
        Assert.Contains(42, second.EnrolledStudentIds);
    }

    [Fact]
    public void Course_booking_is_all_or_nothing()
    {
        var open = Class(1);
        var full = Class(2, 7, capacity: 1);
        full.AddStudent(7);
        var course = new Course("Salsa", open, full);

        Assert.Throws<EnrollmentException>(() => course.AddStudent(42));

        Assert.DoesNotContain(42, open.EnrolledStudentIds); // the spot taken before the failure was released
        Assert.Equal(10, open.FreeSpots);
    }

    [Fact]
    public void A_course_cannot_book_the_same_class_twice()
    {
        var shared = Class(1);
        var salsa = new Course("Salsa", shared, Class(2, daysLater: 7));

        Assert.Throws<InvalidOperationException>(() => new Course("Twice", shared, shared));
        Assert.Throws<InvalidOperationException>(() => new Course("Overlap", salsa, new Course("Other", shared)));
    }

    [Fact]
    public void A_course_cannot_contain_itself()
    {
        var inner = new Course("Inner", Class(1));
        var outer = new Course("Outer", inner);

        Assert.Throws<InvalidOperationException>(() => inner.Add(outer));
    }
}
