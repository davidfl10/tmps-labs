using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain.Schedule;

namespace DanceSchool.App.Infrastructure.Persistence;

public class InMemoryCourseCatalog : ICourseCatalog
{
    private readonly Dictionary<string, IScheduleComponent> _courses = [];

    public void Add(string key, IScheduleComponent course)
    {
        if (!_courses.TryAdd(key, course))
            throw new InvalidOperationException($"A course '{key}' already exists.");
    }

    public IScheduleComponent? Find(string key) => _courses.GetValueOrDefault(key);

    public IReadOnlyList<IScheduleComponent> GetAll() => _courses.Values.ToList();
}
