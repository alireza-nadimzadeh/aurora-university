using System.ComponentModel.DataAnnotations;

namespace Aurora.Domain.Entities;

public class Mark
{
    public int Id { get; set; }

    [Required] public User Student { get; set; } = null!;

    [Required] public Module Module { get; set; } = null!;

    [Range(0, 100)] public double PrimaryScore { get; set; }

    [Range(0, 100)] public double? ResitScore { get; set; }

    [Range(0, 1)] public double Weight { get; set; }

    [Required] public DateTime AssessmentDateUtc { get; set; }
}