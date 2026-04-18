using Finances.Application.Abstractions;
using Finances.Application.DTOs.Incomes;
using Finances.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finances.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/incomes")]
public sealed class IncomesController(IIncomeService incomeService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<IncomeDto>>>> GetAll(CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyCollection<IncomeDto>>.Ok(await incomeService.GetAsync(cancellationToken)));

    [HttpGet("options")]
    public async Task<ActionResult<ApiResponse<IncomeOptionsDto>>> GetOptions(CancellationToken cancellationToken)
        => Ok(ApiResponse<IncomeOptionsDto>.Ok(await incomeService.GetOptionsAsync(cancellationToken)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<IncomeDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var income = await incomeService.GetByIdAsync(id, cancellationToken);
        return income is null ? NotFound(ApiResponse<IncomeDto>.Fail("Ingreso no encontrado.")) : Ok(ApiResponse<IncomeDto>.Ok(income));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<IncomeDto>>> Create(CreateIncomeDto request, CancellationToken cancellationToken)
        => Ok(ApiResponse<IncomeDto>.Ok(await incomeService.CreateAsync(request, cancellationToken), "Ingreso creado."));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<IncomeDto>>> Update(Guid id, UpdateIncomeDto request, CancellationToken cancellationToken)
    {
        var income = await incomeService.UpdateAsync(id, request, cancellationToken);
        return income is null ? NotFound(ApiResponse<IncomeDto>.Fail("Ingreso no encontrado.")) : Ok(ApiResponse<IncomeDto>.Ok(income, "Ingreso actualizado."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await incomeService.DeleteAsync(id, cancellationToken);
        return deleted
            ? Ok(ApiResponse<object>.Ok(new { id }, "Ingreso eliminado."))
            : NotFound(ApiResponse<object>.Fail("Ingreso no encontrado."));
    }
}
