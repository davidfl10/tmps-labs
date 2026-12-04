using DanceSchool.App.Abstractions;
using DanceSchool.App.Domain;
using DanceSchool.App.Domain.Builders;
using DanceSchool.App.Domain.Schedule;
using DanceSchool.App.Services.Scheduling;

namespace DanceSchool.App.Infrastructure.Persistence;

public static class SeedData
{
    public const string SalsaBeginners = "salsa-beginners";
    public const string BachataSensual = "bachata-sensual";
    public const string HipHopChoreo = "hiphop-choreo";

    public const string SalsaCourse = "salsa-course";
    public const string BachataCourse = "bachata-course";
    public const string HipHopCourse = "hiphop-course";
    public const string LatinMix = "latin-mix";

    private static readonly string[] WeeklyClasses = [SalsaBeginners, BachataSensual, HipHopChoreo];

    public static void PopulateStudents(IStudentRepository students)
    {
        students.Add(new Student(1, "Ana", "Popescu", "ana.popescu@mail.md", "+373 69 111 111", HasStudentCard: true));
        students.Add(new Student(2, "Ion", "Rusu", "ion.rusu@mail.md", "+373 69 222 222"));
        students.Add(new Student(3, "Maria", "Ceban", "maria.ceban@mail.md", "+373 69 333 333", HasStudentCard: true));
        students.Add(new Student(4, "Victor", "Lungu", "victor.lungu@mail.md", "+373 69 444 444"));
    }

    /// <summary>Builder: every template is assembled step by step, then registered once as a prototype.</summary>
    public static ClassTemplateRegistry CreateClassTemplates()
    {
        var elena = new Instructor(1, "Elena", "Moraru", DanceStyle.Salsa);
        var andrei = new Instructor(2, "Andrei", "Munteanu", DanceStyle.HipHop);

        var templates = new ClassTemplateRegistry();
        templates.Register(SalsaBeginners, new DanceClassBuilder()
            .Named("Salsa Beginners")
            .TaughtBy(elena) // style defaults to the instructor's specialty: Salsa
            .StartingAt(new DateTime(2026, 10, 19, 18, 0, 0))
            .WithCapacity(10)
            .Build());
        templates.Register(BachataSensual, new DanceClassBuilder()
            .Named("Bachata Sensual")
            .OfStyle(DanceStyle.Bachata)
            .TaughtBy(elena)
            .StartingAt(new DateTime(2026, 10, 20, 19, 30, 0))
            .WithCapacity(8)
            .Build());
        templates.Register(HipHopChoreo, new DanceClassBuilder()
            .Named("Hip-Hop Choreo")
            .TaughtBy(andrei)
            .StartingAt(new DateTime(2026, 10, 21, 17, 0, 0))
            .WithCapacity(2)
            .Build());
        return templates;
    }

    /// <summary>Prototype: every weekly occurrence is a clone of its template with a new id and date.</summary>
    public static void PopulateSchedule(IDanceClassRepository classes, ClassTemplateRegistry templates, int weeks)
    {
        var id = 1;
        for (var week = 0; week < weeks; week++)
            foreach (var key in WeeklyClasses)
                classes.Add(templates.CreateForWeek(key, id++, week));
    }

    /// <summary>
    /// Composite: every weekly series becomes a course (leaves = the cloned classes),
    /// and the salsa and bachata courses together form the "Latin Mix" program (a course of courses).
    /// </summary>
    public static void PopulateCourses(ICourseCatalog catalog, IDanceClassRepository classes)
    {
        var salsa = SeriesOf(classes, "Salsa Beginners");
        var bachata = SeriesOf(classes, "Bachata Sensual");

        catalog.Add(SalsaCourse, salsa);
        catalog.Add(BachataCourse, bachata);
        catalog.Add(HipHopCourse, SeriesOf(classes, "Hip-Hop Choreo"));
        catalog.Add(LatinMix, new Course("Latin Mix", salsa, bachata));
    }

    private static Course SeriesOf(IDanceClassRepository classes, string className)
    {
        var occurrences = classes.GetAll().Where(c => c.Name == className).ToList();
        return new Course($"{className} - {occurrences.Count} weeks", occurrences);
    }
}
