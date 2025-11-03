using Aurora.Domain.Entities;

namespace Aurora.Domain.Helpers;

public class Session
{
    public DayOfWeek Day { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? LocationOrLink { get; set; }
}

public static class SeminarAllocator
{
    public static (Dictionary<SeminarGroup, List<User>> Allocations, List<User> UnplacedStudents)
        AllocateSeminars(
            Module targetModule,
            List<SeminarGroup> seminarGroups,
            Dictionary<User, List<Session>> studentTimetables)
    {
        foreach (var group in seminarGroups)
            group.Students ??= new List<User>();

        seminarGroups = seminarGroups
            .OrderBy(g => g.Name)
            .ThenBy(g => g.Id)
            .ToList();

        var allocations = seminarGroups.ToDictionary(g => g, g => g.Students);
        var unplaced = new List<User>();

        var students = targetModule.Students
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ToList();

        foreach (var student in students)
        {
            var sessions = studentTimetables.TryGetValue(student, out var list)
                ? list
                : new List<Session>();

            var placed = false;
            foreach (var group in seminarGroups)
            {
                if (group.Students.Count >= group.Capacity)
                    continue;

                if (HasClash(group, sessions))
                    continue;

                group.Students.Add(student);
                placed = true;
                break;
            }

            if (!placed)
                unplaced.Add(student);
        }

        return (allocations, unplaced);
    }


    private static bool HasClash(SeminarGroup group, List<Session> sessions)
    {
        return sessions.Any(s =>
            s.Day == group.Day &&
            TimesOverlap(s.StartTime, s.EndTime, group.StartTime, group.EndTime));
    }

    private static bool TimesOverlap(DateTime start1, DateTime end1, DateTime start2, DateTime end2)
    {
        return start1 < end2 && start2 < end1;
    }
}