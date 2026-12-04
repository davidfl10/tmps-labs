using DanceSchool.App.Domain.Schedule;

namespace DanceSchool.App.Abstractions;

/// <summary>Courses and programs on sale, by key. Stores them only as <see cref="IScheduleComponent"/>.</summary>
public interface ICourseCatalog
{
    void Add(string key, IScheduleComponent course);
    IScheduleComponent? Find(string key);
    IReadOnlyList<IScheduleComponent> GetAll();
}
