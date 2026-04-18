using Finances.Application.Abstractions;
using Finances.Application.DTOs.Settings;
using Finances.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finances.Api.Controllers;

[ApiController]
[Authorize(Roles = "Administrator")]
[Route("api/settings")]
public sealed class SettingsController(ISettingsService settingsService) : ControllerBase
{
    [HttpGet("user")]
    public async Task<ActionResult<ApiResponse<UserSettingDto>>> GetUserSettings(CancellationToken cancellationToken)
        => Ok(ApiResponse<UserSettingDto>.Ok(await settingsService.GetUserSettingsAsync(cancellationToken)));
}
