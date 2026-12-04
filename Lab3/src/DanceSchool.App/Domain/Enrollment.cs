using DanceSchool.App.Domain.Schedule;
using DanceSchool.App.Domain.Subscriptions;

namespace DanceSchool.App.Domain;

public class Enrollment
{
    public Enrollment(Student student, IScheduleComponent booking, ISubscription subscription, decimal finalPrice, DateTime enrolledAt)
    {
        Student = student;
        Booking = booking;
        Subscription = subscription;
        FinalPrice = finalPrice;
        EnrolledAt = enrolledAt;
    }

    public Student Student { get; }

    /// <summary>What was booked: a single class or a whole course (Composite).</summary>
    public IScheduleComponent Booking { get; }

    public ISubscription Subscription { get; }
    public decimal FinalPrice { get; }
    public DateTime EnrolledAt { get; }
    public int ClassesAttended { get; private set; }

    public bool CanAttendNextClass => Subscription.CanAttend(ClassesAttended);

    public void RegisterAttendance()
    {
        if (!CanAttendNextClass)
            throw new EnrollmentException($"{Subscription.Name} of {Student.FullName} is used up.");

        ClassesAttended++;
    }
}
