using Aurora.Domain.Entities;


namespace Aurora.Domain.Helpers;

public static class ProgressionCalculator
{
    public class TermResult
    {
        public User Student { get; set; } = null!;
        public double Average { get; set; }
        public DateTime MinDateUtc { get; set; }
        public DateTime MaxDateUtc { get; set; }
        public string Decision { get; set; } = string.Empty;
    }

    public static double CalculateModuleMark(List<Mark> marks)
    {
        if (marks.Count == 0)
            return 0.0;

        double weightedSum = 0.0;
        double totalWeight = 0.0;

        foreach (var m in marks)
        {
            var bestScore = m.ResitScore.HasValue
                ? Math.Max(m.PrimaryScore, m.ResitScore.Value)
                : m.PrimaryScore;

            weightedSum += bestScore * m.Weight;
            totalWeight += m.Weight;
        }

        if (totalWeight <= 0)
            return 0.0;

        return weightedSum / totalWeight;
    }


    public static TermResult CalculateTermResult(User student, List<Mark> allMarks)
    {
        if (allMarks.Count == 0)
        {
            return new TermResult
            {
                Student = student,
                Average = 0.0,
                MinDateUtc = DateTime.MinValue,
                MaxDateUtc = DateTime.MinValue,
                Decision = "No Data"
            };
        }

        var marksByModule = allMarks
            .Where(m => m.Student.Id == student.Id)
            .GroupBy(m => m.Module)
            .ToList();

        double totalWeighted = 0.0;
        double totalCredits = 0.0;
        DateTime minDate = DateTime.MaxValue;
        DateTime maxDate = DateTime.MinValue;

        foreach (var group in marksByModule)
        {
            var module = group.Key;
            var moduleMarks = group.ToList();
            var moduleMark = CalculateModuleMark(moduleMarks);

            totalWeighted += moduleMark * module.Credits;
            totalCredits += module.Credits;

            var moduleMin = moduleMarks.Min(m => m.AssessmentDateUtc);
            var moduleMax = moduleMarks.Max(m => m.AssessmentDateUtc);
            if (moduleMin < minDate) minDate = moduleMin;
            if (moduleMax > maxDate) maxDate = moduleMax;
        }

        var average = totalCredits > 0 ? totalWeighted / totalCredits : 0.0;
        average = Math.Round(average, 1, MidpointRounding.AwayFromZero);

        var decision = average >= 40.0 ? "Pass" : "Refer";

        return new TermResult
        {
            Student = student,
            Average = average,
            MinDateUtc = minDate == DateTime.MaxValue ? DateTime.MinValue : minDate,
            MaxDateUtc = maxDate == DateTime.MinValue ? DateTime.MinValue : maxDate,
            Decision = decision
        };
    }
}