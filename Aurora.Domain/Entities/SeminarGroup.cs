using System.ComponentModel.DataAnnotations;

namespace Aurora.Domain.Entities;

public class SeminarGroup
{
    public int Id { get; set; }

    [Required] public Module Module { get; set; } = null!;

    [Required, StringLength(20)] public string Name { get; set; } = string.Empty;

    [Range(1, 200)] public int Capacity { get; set; }
    public string? LocationOrLink { get; set; }

    [Required] public DayOfWeek Day { get; set; }

    [Required] public DateTime StartTime { get; set; }

    [Required] public DateTime EndTime { get; set; }
    [Required] public List<User> Students { get; set; } = new List<User>();
}