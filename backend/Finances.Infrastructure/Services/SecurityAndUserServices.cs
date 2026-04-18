using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Finances.Application.Abstractions;
using Finances.Application.DTOs.Auth;
using Finances.Application.DTOs.Users;
using Finances.Application.Interfaces.Repositories;
using Finances.Application.Interfaces.Services;
using Finances.Domain.Entities;
using Finances.Domain.Enums;
using Finances.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Finances.Infrastructure.Services;

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public CurrentUserContext GetCurrentUser()
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return new CurrentUserContext();
        }

        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        return new CurrentUserContext
        {
            UserId = userId,
            Email = user.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            Roles = user.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray()
        };
    }
}

public sealed class PasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);
    public bool Verify(string password, string passwordHash) => BCrypt.Net.BCrypt.Verify(password, passwordHash);
}

public sealed class JwtTokenService(IConfiguration configuration) : IJwtTokenService
{
    public string GenerateAccessToken(User user, IReadOnlyCollection<string> roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}")
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));
        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public sealed class AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher, IJwtTokenService jwtTokenService, FinancesDbContext dbContext) : IAuthService
{
    private static readonly HashSet<string> AdministratorEmails = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin@finances.local",
        "rdfajardos@gmail.com"
    };

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (exists is not null) throw new InvalidOperationException("El correo ya existe.");

        var roleType = AdministratorEmails.Contains(normalizedEmail) ? UserRoleType.Administrator : UserRoleType.PrimaryUser;
        var role = await dbContext.Roles.FirstAsync(x => x.Name == roleType.ToString(), cancellationToken);
        var user = new User
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = normalizedEmail,
            Phone = request.Phone,
            PreferredCurrency = request.PreferredCurrency,
            TimeZone = request.TimeZone,
            PasswordHash = passwordHasher.Hash(request.Password),
            Status = UserStatus.Active,
            UserRoles = [new UserRole { RoleId = role.Id }]
        };

        await userRepository.AddAsync(user, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        await dbContext.FinancialAccounts.AddAsync(new FinancialAccount
        {
            UserId = user.Id,
            Name = "Cuenta principal",
            AccountType = "Cashflow",
            CurrencyCode = user.PreferredCurrency,
            CurrentBalance = 0
        }, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return BuildResponse(user, new[] { role.Name });
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken) ?? throw new UnauthorizedAccessException("Credenciales inválidas.");
        if (!passwordHasher.Verify(request.Password, user.PasswordHash)) throw new UnauthorizedAccessException("Credenciales inválidas.");
        await EnsureKnownAdministratorRoleAsync(user, cancellationToken);
        var roles = user.UserRoles.Select(x => x.Role.Name).ToArray();
        return BuildResponse(user, roles);
    }

    private async Task EnsureKnownAdministratorRoleAsync(User user, CancellationToken cancellationToken)
    {
        if (!AdministratorEmails.Contains(user.Email))
        {
            return;
        }

        if (user.UserRoles.Any(x => x.Role.Name == UserRoleType.Administrator.ToString()) && user.UserRoles.Count == 1)
        {
            return;
        }

        var adminRole = await dbContext.Roles.FirstAsync(x => x.Name == UserRoleType.Administrator.ToString(), cancellationToken);
        dbContext.UserRoles.RemoveRange(user.UserRoles);
        user.UserRoles.Clear();
        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = adminRole.Id, Role = adminRole });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private AuthResponseDto BuildResponse(User user, IReadOnlyCollection<string> roles) => new()
    {
        AccessToken = jwtTokenService.GenerateAccessToken(user, roles),
        ExpiresAt = DateTime.UtcNow.AddHours(8),
        UserId = user.Id,
        FullName = $"{user.FirstName} {user.LastName}",
        Roles = roles
    };
}

public sealed class UserService(IUserRepository userRepository, ICurrentUserService currentUserService, IPasswordHasher passwordHasher, FinancesDbContext dbContext) : IUserService
{
    public async Task<IReadOnlyCollection<UserDto>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var users = await userRepository.GetAccessibleUsersAsync(current.UserId, current.Roles.Contains("Administrator"), cancellationToken);
        return users.Select(MapUser).ToArray();
    }

    public async Task<UserDto?> GetUserAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null) return null;
        var isAdmin = current.Roles.Contains("Administrator");
        if (!isAdmin && user.Id != current.UserId && user.PrimaryUserId != current.UserId) return null;
        return MapUser(user);
    }

    public async Task<UserDto> CreateUserAsync(CreateUserDto request, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var role = await dbContext.Roles.FirstAsync(x => x.Name == UserRoleType.AssociatedUser.ToString(), cancellationToken);
        var user = new User
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email.Trim().ToLowerInvariant(),
            Phone = request.Phone,
            PreferredCurrency = request.PreferredCurrency,
            TimeZone = request.TimeZone,
            PrimaryUserId = request.PrimaryUserId ?? current.UserId,
            PasswordHash = passwordHasher.Hash(request.Password),
            UserRoles = [new UserRole { RoleId = role.Id }]
        };
        await userRepository.AddAsync(user, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);
        await dbContext.FinancialAccounts.AddAsync(new FinancialAccount { UserId = user.Id, Name = "Cuenta principal", AccountType = "Cashflow", CurrencyCode = user.PreferredCurrency }, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapUser(user);
    }

    public async Task<UserDto?> UpdateUserAsync(Guid id, UpdateUserDto request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null) return null;

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedEmail)) throw new InvalidOperationException("El correo es obligatorio.");

        var existingEmailUser = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (existingEmailUser is not null && existingEmailUser.Id != user.Id) throw new InvalidOperationException("El correo ya existe.");

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.Email = normalizedEmail;
        user.Phone = request.Phone;
        user.PreferredCurrency = request.PreferredCurrency;
        user.TimeZone = request.TimeZone;
        user.Status = request.Status;
        user.PrimaryUserId = request.Role == UserRoleType.Administrator ? null : request.PrimaryUserId;

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            user.PasswordHash = passwordHasher.Hash(request.Password);
        }

        var targetRoleType = request.Role == UserRoleType.Administrator ? UserRoleType.Administrator : UserRoleType.PrimaryUser;
        var targetRole = await dbContext.Roles.FirstAsync(x => x.Name == targetRoleType.ToString(), cancellationToken);
        dbContext.UserRoles.RemoveRange(user.UserRoles);
        user.UserRoles.Clear();
        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = targetRole.Id, Role = targetRole });

        await userRepository.SaveChangesAsync(cancellationToken);
        return MapUser(user);
    }
    public async Task<bool> DeleteUserAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        if (id == current.UserId) throw new InvalidOperationException("No puedes eliminar tu propio usuario administrador.");

        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null) return false;

        user.IsDeleted = true;
        user.IsActive = false;
        user.Status = UserStatus.Inactive;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = current.UserId;

        var associatedUsers = await dbContext.Users.Where(x => x.PrimaryUserId == user.Id && !x.IsDeleted).ToListAsync(cancellationToken);
        foreach (var associatedUser in associatedUsers)
        {
            associatedUser.PrimaryUserId = null;
            associatedUser.UpdatedAt = DateTime.UtcNow;
            associatedUser.UpdatedBy = current.UserId;
        }

        await userRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static UserDto MapUser(User user) => new()
    {
        Id = user.Id,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Email = user.Email,
        Phone = user.Phone,
        PreferredCurrency = user.PreferredCurrency,
        TimeZone = user.TimeZone,
        Status = user.Status,
        PrimaryUserId = user.PrimaryUserId,
        Roles = user.UserRoles.Select(x => x.Role.Name).ToArray()
    };
}
