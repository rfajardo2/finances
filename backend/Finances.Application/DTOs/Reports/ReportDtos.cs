namespace Finances.Application.DTOs.Reports;

public sealed class ReportFilterDto { public DateOnly From { get; set; } public DateOnly To { get; set; } }
public sealed class FinancialReportDto { public decimal TotalIncome { get; set; } public decimal TotalExpense { get; set; } public decimal NetBalance { get; set; } public IReadOnlyCollection<ReportRowDto> IncomeRows { get; set; } = Array.Empty<ReportRowDto>(); public IReadOnlyCollection<ReportRowDto> ExpenseRows { get; set; } = Array.Empty<ReportRowDto>(); }
public sealed class ReportRowDto { public string Category { get; set; } = string.Empty; public decimal Amount { get; set; } }
