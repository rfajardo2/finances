using System.ComponentModel.DataAnnotations;
using Finances.Domain.Enums;

namespace Finances.Application.DTOs.Auth;

public sealed class LoginRequestDto
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public sealed class RegisterRequestDto
{
    [Required, StringLength(100)] public string FirstName { get; set; } = string.Empty;
    [Required, StringLength(100)] public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
    public string PreferredCurrency { get; set; } = "COP";
    public string TimeZone { get; set; } = "America/Bogota";
    public UserRoleType Role { get; set; } = UserRoleType.PrimaryUser;
}
public sealed class AuthResponseDto { public string AccessToken { get; set; } = string.Empty; public DateTime ExpiresAt { get; set; } public Guid UserId { get; set; } public string FullName { get; set; } = string.Empty; public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>(); }
