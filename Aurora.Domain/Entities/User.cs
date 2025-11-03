using System.ComponentModel.DataAnnotations;
using Aurora.Domain.Enums;

namespace Aurora.Domain.Entities;

public class User
{
    public int Id { get; set; }

    [Required, StringLength(100)] public string LastName { get; set; } = string.Empty;
    [Required, StringLength(100)] public string FirstName { get; set; } = string.Empty;

    [Required] public UserRole Role { get; set; }

    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
}