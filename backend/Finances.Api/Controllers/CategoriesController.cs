using Finances.Application.Abstractions;
using Finances.Application.DTOs.Categories;
using Finances.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finances.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/categories")]
public sealed class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    [HttpGet("income")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<IncomeCategoryDto>>>> GetIncome(CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyCollection<IncomeCategoryDto>>.Ok(await categoryService.GetIncomeCategoriesAsync(cancellationToken)));

    [HttpGet("expense")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<ExpenseCategoryDto>>>> GetExpense(CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyCollection<ExpenseCategoryDto>>.Ok(await categoryService.GetExpenseCategoriesAsync(cancellationToken)));

    [HttpPost("income")]
    public async Task<ActionResult<ApiResponse<IncomeCategoryDto>>> CreateIncome(CreateCategoryDto request, CancellationToken cancellationToken)
        => Ok(ApiResponse<IncomeCategoryDto>.Ok(await categoryService.CreateIncomeCategoryAsync(request, cancellationToken), "Categoría creada."));

    [HttpPost("expense")]
    public async Task<ActionResult<ApiResponse<ExpenseCategoryDto>>> CreateExpense(CreateCategoryDto request, CancellationToken cancellationToken)
        => Ok(ApiResponse<ExpenseCategoryDto>.Ok(await categoryService.CreateExpenseCategoryAsync(request, cancellationToken), "Categoría creada."));
}
