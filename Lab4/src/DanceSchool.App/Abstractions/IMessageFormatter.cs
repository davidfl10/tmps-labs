using DanceSchool.App.Domain;

namespace DanceSchool.App.Abstractions;

/// <summary>Writes the text of each notification in the style and length its channel allows.</summary>
public interface IMessageFormatter
{
    string EnrollmentConfirmed(Enrollment enrollment);

    /// <summary>Tells the student the new status of the enrollment.</summary>
    string StatusChanged(Enrollment enrollment);
}
