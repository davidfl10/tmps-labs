using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain.Schedule;

namespace DanceSchool.App.Presentation;

/// <summary>
/// Composite client: prints every course as a tree. It walks <see cref="IScheduleComponent.Children"/>
/// and never asks whether a node is a single class or a course.
/// </summary>
public class CourseCatalogPrinter
{
    private readonly ICourseCatalog _catalog;
    private readonly TextWriter _output;

    public CourseCatalogPrinter(ICourseCatalog catalog, TextWriter output)
    {
        _catalog = catalog;
        _output = output;
    }

    public void Print()
    {
        foreach (var course in _catalog.GetAll())
            Print(course, depth: 1);
    }

    private void Print(IScheduleComponent node, int depth)
    {
        var label = new string(' ', depth * 2) + node.Name;
        _output.WriteLine(
            $"{label,-36} {node.ClassCount,2} class(es)  from {node.StartsAt:ddd dd MMM HH:mm}  free spots {node.FreeSpots}");

        foreach (var child in node.Children)
            Print(child, depth + 1);
    }
}
