using Finances.Application.Abstractions;
using Finances.Application.DTOs.Auth;
using Finances.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Finances.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Register(RegisterRequestDto request, CancellationToken cancellationToken)
        => Ok(ApiResponse<AuthResponseDto>.Ok(await authService.RegisterAsync(request, cancellationToken), "Usuario registrado."));

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Login(LoginRequestDto request, CancellationToken cancellationToken)
        => Ok(ApiResponse<AuthResponseDto>.Ok(await authService.LoginAsync(request, cancellationToken), "Sesión iniciada."));
}
