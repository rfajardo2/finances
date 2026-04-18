using Finances.Application.Abstractions;
using Finances.Application.DTOs.Checklist;
using Finances.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finances.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/checklist")]
public sealed class ChecklistController(IChecklistService checklistService) : ControllerBase
{
    [HttpGet("pending")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<ChecklistItemDto>>>> GetPending([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyCollection<ChecklistItemDto>>.Ok(await checklistService.GetPendingAsync(from, to, cancellationToken)));

    [HttpPost("quick")]
    public async Task<ActionResult<ApiResponse<ChecklistItemDto>>> CreateQuickItem(CreateQuickChecklistItemDto request, CancellationToken cancellationToken)
        => Ok(ApiResponse<ChecklistItemDto>.Ok(await checklistService.CreateQuickItemAsync(request, cancellationToken), "Pendiente agregado al checklist."));

    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<ChecklistItemDto>>> UpdateStatus(Guid id, UpdateChecklistStatusDto request, CancellationToken cancellationToken)
    {
        var item = await checklistService.UpdateStatusAsync(id, request, cancellationToken);
        return item is null ? NotFound(ApiResponse<ChecklistItemDto>.Fail("Item de checklist no encontrado.")) : Ok(ApiResponse<ChecklistItemDto>.Ok(item, "Checklist actualizado."));
    }
}
