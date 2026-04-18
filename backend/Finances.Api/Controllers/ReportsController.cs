using Finances.Application.Abstractions;
using Finances.Application.DTOs.Reports;
using Finances.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finances.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportsController(IReportService reportService) : ControllerBase
{
    [HttpGet("financial")]
    public async Task<ActionResult<ApiResponse<FinancialReportDto>>> GetFinancial([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken cancellationToken)
        => Ok(ApiResponse<FinancialReportDto>.Ok(await reportService.GetFinancialReportAsync(new ReportFilterDto { From = from, To = to }, cancellationToken)));
}
