using Finances.Application.Abstractions;
using Finances.Application.DTOs.Expenses;
using Finances.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finances.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/expenses")]
public sealed class ExpensesController(IExpenseService expenseService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<ExpenseDto>>>> GetAll(CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyCollection<ExpenseDto>>.Ok(await expenseService.GetAsync(cancellationToken)));

    [HttpGet("options")]
    public async Task<ActionResult<ApiResponse<ExpenseOptionsDto>>> GetOptions(CancellationToken cancellationToken)
        => Ok(ApiResponse<ExpenseOptionsDto>.Ok(await expenseService.GetOptionsAsync(cancellationToken)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<ExpenseDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var expense = await expenseService.GetByIdAsync(id, cancellationToken);
        return expense is null ? NotFound(ApiResponse<ExpenseDto>.Fail("Egreso no encontrado.")) : Ok(ApiResponse<ExpenseDto>.Ok(expense));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ExpenseDto>>> Create(CreateExpenseDto request, CancellationToken cancellationToken)
        => Ok(ApiResponse<ExpenseDto>.Ok(await expenseService.CreateAsync(request, cancellationToken), "Egreso creado."));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<ExpenseDto>>> Update(Guid id, UpdateExpenseDto request, CancellationToken cancellationToken)
    {
        var expense = await expenseService.UpdateAsync(id, request, cancellationToken);
        return expense is null ? NotFound(ApiResponse<ExpenseDto>.Fail("Egreso no encontrado.")) : Ok(ApiResponse<ExpenseDto>.Ok(expense, "Egreso actualizado."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await expenseService.DeleteAsync(id, cancellationToken);
        return deleted
            ? Ok(ApiResponse<object>.Ok(new { id }, "Egreso eliminado."))
            : NotFound(ApiResponse<object>.Fail("Egreso no encontrado."));
    }
}
