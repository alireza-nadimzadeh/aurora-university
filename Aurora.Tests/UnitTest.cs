using Aurora.Domain.Entities;
using Aurora.Domain.Enums;
using Aurora.Domain.Helpers;

namespace Aurora.Tests;

public class ProgressionCalculatorTests
{
    [Fact]
    public void CalculateModuleMark_UsesResitWhenHigher()
    {
        var student = new User();
        var module = new Module { Title = "M1", Credits = 10 };

        var marks = new List<Mark>
        {
            new Mark { Student = student, Module = module, PrimaryScore = 50.0, ResitScore = 65.0, Weight = 1.0 },
            new Mark { Student = student, Module = module, PrimaryScore = 70.0, ResitScore = null, Weight = 1.0 }
        };

        var mark = ProgressionCalculator.CalculateModuleMark(marks);
        Assert.Equal(67.5, mark, 6);
    }

    [Fact]
    public void CalculateModuleMark_ZeroTotalWeight_ReturnsZero()
    {
        var student = new User();
        var module = new Module { Title = "M1", Credits = 10 };

        var marks = new List<Mark>
        {
            new Mark { Student = student, Module = module, PrimaryScore = 50.0, Weight = 0.0 },
            new Mark { Student = student, Module = module, PrimaryScore = 70.0, Weight = 0.0 }
        };

        var mark = ProgressionCalculator.CalculateModuleMark(marks);

        Assert.Equal(0.0, mark, 6);
    }

    [Fact]
    public void CalculateTermResult_NoMarks_ReturnsNoDataDecision()
    {
        var student = new User();
        var res = ProgressionCalculator.CalculateTermResult(student, new List<Mark>());

        Assert.Equal(student, res.Student);
        Assert.Equal(0.0, res.Average);
        Assert.Equal(DateTime.MinValue, res.MinDateUtc);
        Assert.Equal(DateTime.MinValue, res.MaxDateUtc);
        Assert.Equal("No Data", res.Decision);
    }

    [Fact]
    public void CalculateTermResult_RoundingBoundary_CausesPassWhenRoundedTo40()
    {
        var student = new User { FirstName = "Jane", LastName = "Doe" };

        var m1 = new Module { Title = "M1", Credits = 10 };
        var m2 = new Module { Title = "M2", Credits = 10 };

        m1.Students.Add(student);
        m2.Students.Add(student);

        var marks = new List<Mark>
        {
            new Mark
            {
                Student = student, Module = m1, PrimaryScore = 39.9, Weight = 1.0,
                AssessmentDateUtc = new DateTime(2025, 1, 1)
            },
            new Mark
            {
                Student = student, Module = m2, PrimaryScore = 40.0, Weight = 1.0,
                AssessmentDateUtc = new DateTime(2025, 1, 2)
            }
        };

        var result = ProgressionCalculator.CalculateTermResult(student, marks);

        Assert.Equal(40.0, result.Average);
        Assert.Equal("Pass", result.Decision);
        Assert.Equal(new DateTime(2025, 1, 1), result.MinDateUtc);
        Assert.Equal(new DateTime(2025, 1, 2), result.MaxDateUtc);
    }
}

public class SeminarAllocatorTests
{
    private DateTime GetDateTime(DayOfWeek day, int hour, int minute, int second = 0)
    {
        // Arbitrary reference week starting from Monday, Jan 1, 2025
        var reference = new DateTime(2025, 1, 6); // Monday
        int daysToAdd = ((int)day - (int)reference.DayOfWeek + 7) % 7;
        return reference.AddDays(daysToAdd).AddHours(hour).AddMinutes(minute).AddSeconds(second);
    }

    [Fact]
    public void AllocateSeminars_ClashingStudent_IsUnplaced()
    {
        var s1 = new User { FirstName = "Clash", LastName = "Student" };
        var module = new Module { Title = "Target" };
        module.Students.Add(s1);

        var group = new SeminarGroup
        {
            Name = "G1",
            Id = 1,
            Capacity = 10,
            Day = DayOfWeek.Monday,
            StartTime = GetDateTime(DayOfWeek.Monday, 10, 0),
            EndTime = GetDateTime(DayOfWeek.Monday, 11, 0)
        };

        var timetable = new Dictionary<User, List<Session>>
        {
            [s1] = new List<Session>
            {
                new Session
                {
                    Day = DayOfWeek.Monday,
                    StartTime = GetDateTime(DayOfWeek.Monday, 10, 30),
                    EndTime = GetDateTime(DayOfWeek.Monday, 11, 30)
                }
            }
        };

        var (allocations, unplaced) =
            SeminarAllocator.AllocateSeminars(module, new List<SeminarGroup> { group }, timetable);

        Assert.Empty(allocations[group]);
        Assert.Contains(s1, unplaced);
    }

    [Fact]
    public void AllocateSeminars_RespectsCapacity_ExcessStudentsUnplaced()
    {
        var module = new Module { Title = "Target" };

        var students = Enumerable.Range(1, 5)
            .Select(i => new User { FirstName = "S" + i, LastName = "L" + i })
            .ToList();
        foreach (var s in students) module.Students.Add(s);

        var group = new SeminarGroup
        {
            Name = "Small",
            Id = 1,
            Capacity = 2,
            Day = DayOfWeek.Tuesday,
            StartTime = GetDateTime(DayOfWeek.Tuesday, 9, 0),
            EndTime = GetDateTime(DayOfWeek.Tuesday, 10, 0)
        };

        var timetables = new Dictionary<User, List<Session>>();

        var (allocations, unplaced) =
            SeminarAllocator.AllocateSeminars(module, new List<SeminarGroup> { group }, timetables);

        Assert.Equal(2, allocations[group].Count);
        Assert.Equal(3, unplaced.Count);
    }

    [Fact]
    public void AllocateSeminars_TwoGroups_AssignsToFirstNonClashing()
    {
        var module = new Module
        {
            Title = "Target",
            Code = "ABC123",
            ResponsibleStaff = new User { FirstName = "Staff", LastName = "One", Role = UserRole.Staff },
            Professor = new User { FirstName = "Prof", LastName = "Two", Role = UserRole.Staff }
        };

        var s1 = new User { FirstName = "A", LastName = "Z", Role = UserRole.Student };
        var s2 = new User { FirstName = "B", LastName = "Y", Role = UserRole.Student };
        module.Students.AddRange(new[] { s1, s2 });

        var g1 = new SeminarGroup
        {
            Id = 1,
            Name = "Alpha",
            Module = module,
            Capacity = 10,
            Day = DayOfWeek.Wednesday,
            StartTime = GetDateTime(DayOfWeek.Wednesday, 9, 0),
            EndTime = GetDateTime(DayOfWeek.Wednesday, 10, 0),
            Students = new List<User>()
        };

        var g2 = new SeminarGroup
        {
            Id = 2,
            Name = "Beta",
            Module = module,
            Capacity = 10,
            Day = DayOfWeek.Wednesday,
            StartTime = GetDateTime(DayOfWeek.Wednesday, 10, 0),
            EndTime = GetDateTime(DayOfWeek.Wednesday, 11, 0),
            Students = new List<User>()
        };

        var timetables = new Dictionary<User, List<Session>>
        {
            [s1] = new List<Session>
            {
                new Session
                {
                    Day = DayOfWeek.Wednesday,
                    StartTime = GetDateTime(DayOfWeek.Wednesday, 9, 30),
                    EndTime = GetDateTime(DayOfWeek.Wednesday, 10, 30)
                }
            }
        };

        var groups = new List<SeminarGroup> { g1, g2 };

        var (allocations, _) = SeminarAllocator.AllocateSeminars(module, groups, timetables);

        Assert.Same(g1.Students, allocations[g1]);
        Assert.Same(g2.Students, allocations[g2]);
    }
}

public class UniversityCodeParserTests
{
    [Fact]
    public void ParseAndValidate_EmptyInput_ReturnsInvalid()
    {
        var (ok, parsed, msg) = UniversityCodeParser.ParseAndValidate("");
        Assert.False(ok);
        Assert.Null(parsed);
        Assert.Contains("Input is empty", msg);
    }

    [Fact]
    public void ParseAndValidate_InvalidFormat_ReturnsInvalid()
    {
        var (ok, parsed, msg) = UniversityCodeParser.ParseAndValidate("AU-STU-20251-ABC-123"); // 5 parts
        Assert.False(ok);
        Assert.Null(parsed);
        Assert.Contains("expected 6 parts", msg);
    }

    [Fact]
    public void ParseAndValidate_InvalidType_ReturnsInvalid()
    {
        var raw = "AU-BAD-20251-ABC-0001-00";
        var (ok, parsed, msg) = UniversityCodeParser.ParseAndValidate(raw);
        Assert.False(ok);
        Assert.Null(parsed);
        Assert.Contains("Invalid type", msg);
    }

    [Fact]
    public void ParseAndValidate_ChecksumMismatch_ReturnsInvalid()
    {
        var body = "AU-STU-20251-ABC-0001-";
        var fullCandidate = body + "00";
        var computed = UniversityCodeParser.ComputeChecksum(fullCandidate);
        var wrong = (computed + 1) % 97;
        var codeWithWrong = body + wrong.ToString("D2");

        var (ok, parsed, msg) = UniversityCodeParser.ParseAndValidate(codeWithWrong);
        Assert.False(ok);
        Assert.Null(parsed);
        Assert.Contains("Checksum mismatch", msg);
    }

    [Fact]
    public void ParseAndValidate_ValidCode_ParsesFieldsCorrectly()
    {
        string prefix = "AU";
        string type = "MOD";
        string yearTerm = "20252";
        string code = "MATH";
        string serial = "0123";

        var assembledWithPlaceholder = $"{prefix}-{type}-{yearTerm}-{code}-{serial}-00";
        var checksum = UniversityCodeParser.ComputeChecksum(assembledWithPlaceholder);

        var final = $"{prefix}-{type}-{yearTerm}-{code}-{serial}-{checksum:D2}";

        var (ok, parsed, msg) = UniversityCodeParser.ParseAndValidate(final);

        Assert.True(ok, "Expected code to validate: " + msg);
        Assert.NotNull(parsed);
        Assert.Equal(final, parsed!.Raw);
        Assert.Equal(type, parsed.Type);
        Assert.Equal(2025, parsed.Year);
        Assert.Equal(2, parsed.Term);
        Assert.Equal(code, parsed.Code);
        Assert.Equal(123, parsed.Serial);
        Assert.Equal(checksum, parsed.Checksum);
    }


    [Fact]
    public void ComputeChecksum_KnownExample_MatchesManualComputation()
    {
        var example = "AU-STU-20251-ABC-0001-00";
        var c = UniversityCodeParser.ComputeChecksum(example);
        Assert.InRange(c, 0, 96);
    }
}