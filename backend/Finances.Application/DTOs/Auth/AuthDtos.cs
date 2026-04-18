using Finances.Domain.Enums;

namespace Finances.Application.DTOs.Auth;

public sealed class LoginRequestDto { public string Email { get; set; } = string.Empty; public string Password { get; set; } = string.Empty; }
public sealed class RegisterRequestDto { public string FirstName { get; set; } = string.Empty; public string LastName { get; set; } = string.Empty; public string Email { get; set; } = string.Empty; public string Phone { get; set; } = string.Empty; public string Password { get; set; } = string.Empty; public string PreferredCurrency { get; set; } = "COP"; public string TimeZone { get; set; } = "America/Bogota"; public UserRoleType Role { get; set; } = UserRoleType.PrimaryUser; }
public sealed class AuthResponseDto { public string AccessToken { get; set; } = string.Empty; public DateTime ExpiresAt { get; set; } public Guid UserId { get; set; } public string FullName { get; set; } = string.Empty; public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>(); }
