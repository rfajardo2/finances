using System.ComponentModel.DataAnnotations;
using Finances.Domain.Enums;

namespace Finances.Application.DTOs.Users;

public sealed class UserDto { public Guid Id { get; set; } public string FirstName { get; set; } = string.Empty; public string LastName { get; set; } = string.Empty; public string Email { get; set; } = string.Empty; public string Phone { get; set; } = string.Empty; public string PreferredCurrency { get; set; } = string.Empty; public string TimeZone { get; set; } = string.Empty; public UserStatus Status { get; set; } public Guid? PrimaryUserId { get; set; } public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>(); }

public sealed class CreateUserDto
{
    [Required, StringLength(100)] public string FirstName { get; set; } = string.Empty;
    [Required, StringLength(100)] public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
    public string PreferredCurrency { get; set; } = "COP";
    public string TimeZone { get; set; } = "America/Bogota";
    public Guid? PrimaryUserId { get; set; }
    public UserRoleType Role { get; set; } = UserRoleType.AssociatedUser;
}

public sealed class UpdateUserDto
{
    [Required, StringLength(100)] public string FirstName { get; set; } = string.Empty;
    [Required, StringLength(100)] public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string PreferredCurrency { get; set; } = "COP";
    public string TimeZone { get; set; } = "America/Bogota";
    public UserStatus Status { get; set; } = UserStatus.Active;
    public UserRoleType Role { get; set; } = UserRoleType.PrimaryUser;
    public Guid? PrimaryUserId { get; set; }
}
