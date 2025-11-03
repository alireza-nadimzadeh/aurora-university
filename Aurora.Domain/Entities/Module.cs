using System.ComponentModel.DataAnnotations;

namespace Aurora.Domain.Entities;

public class Module
{
    public int Id { get; set; }

    [Required, RegularExpression(@"^[A-Z]{3}\d{3}$", ErrorMessage = "Module code must look like ABC123.")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(150)] public string Title { get; set; } = string.Empty;

    [Range(1, 500)] public int Capacity { get; set; }

    [Range(0, 60)] public int Credits { get; set; }

    [Required] public User ResponsibleStaff { get; set; } = null!;
    [Required] public User Professor { get; set; } = null!;
    [Required] public List<User> Students { get; set; } = new List<User>();
}