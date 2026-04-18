using Finances.Application.Abstractions;
using Finances.Application.DTOs.Calendar;
using Finances.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finances.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/calendar")]
public sealed class CalendarController(ICalendarService calendarService) : ControllerBase
{
    [HttpGet("events")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<CalendarEventDto>>>> GetEvents([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyCollection<CalendarEventDto>>.Ok(await calendarService.GetEventsAsync(from, to, cancellationToken)));
}
