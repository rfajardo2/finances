using Finances.Application.Abstractions;
using Finances.Application.DTOs.Users;
using Finances.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finances.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Administrator")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<UserDto>>>> GetAll(CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyCollection<UserDto>>.Ok(await userService.GetUsersAsync(cancellationToken)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<UserDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await userService.GetUserAsync(id, cancellationToken);
        return user is null ? NotFound(ApiResponse<UserDto>.Fail("Usuario no encontrado.")) : Ok(ApiResponse<UserDto>.Ok(user));
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    public async Task<ActionResult<ApiResponse<UserDto>>> Create(CreateUserDto request, CancellationToken cancellationToken)
        => Ok(ApiResponse<UserDto>.Ok(await userService.CreateUserAsync(request, cancellationToken), "Usuario creado."));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Administrator")]
    public async Task<ActionResult<ApiResponse<UserDto>>> Update(Guid id, UpdateUserDto request, CancellationToken cancellationToken)
    {
        var user = await userService.UpdateUserAsync(id, request, cancellationToken);
        return user is null ? NotFound(ApiResponse<UserDto>.Fail("Usuario no encontrado.")) : Ok(ApiResponse<UserDto>.Ok(user, "Usuario actualizado."));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Administrator")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await userService.DeleteUserAsync(id, cancellationToken);
        return deleted ? Ok(ApiResponse<object>.Ok(new { id }, "Usuario eliminado.")) : NotFound(ApiResponse<object>.Fail("Usuario no encontrado."));
    }
}
