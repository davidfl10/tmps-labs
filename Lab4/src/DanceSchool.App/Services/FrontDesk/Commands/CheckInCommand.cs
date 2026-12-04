using DanceSchool.App.Domain;

namespace DanceSchool.App.Services.FrontDesk.Commands;

/// <summary>Concrete command. Receiver: <see cref="AttendanceService"/>. Undo corrects a mistaken check-in.</summary>
public class CheckInCommand : IUndoableCommand
{
    private readonly AttendanceService _receiver;
    private readonly int _studentId;
    private readonly int _classId;
    private Enrollment? _enrollment;

    public CheckInCommand(AttendanceService receiver, int studentId, int classId)
    {
        _receiver = receiver;
        _studentId = studentId;
        _classId = classId;
    }

    public string Description => $"check-in of student #{_studentId} at class #{_classId}";

    public void Execute() => _enrollment = _receiver.CheckIn(_studentId, _classId);

    public void Undo() => (_enrollment ?? throw new InvalidOperationException("Not executed yet.")).UndoCheckIn();
}
