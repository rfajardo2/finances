using System.ComponentModel.DataAnnotations;
using Finances.Domain.Enums;

namespace Finances.Application.DTOs.Incomes;

public sealed class IncomeRecurrenceDto
{
    public bool IsEnabled { get; set; }
    public RecurrenceFrequency Frequency { get; set; } = RecurrenceFrequency.None;
    public int Interval { get; set; } = 1;
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public short? DayOfMonth { get; set; }
    public string? DaysOfWeek { get; set; }
    public string? ExecutionRule { get; set; }
    public string? CustomIntervalUnit { get; set; }
    public bool AutoGeneratePendingOccurrences { get; set; } = true;
    public bool IncludeInCalendar { get; set; } = true;
    public bool IncludeInChecklist { get; set; } = true;
    public bool GenerateNotification { get; set; }
}

public sealed class IncomeMethodOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class FinancialAccountOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
}

public sealed class IncomeOptionsDto
{
    public IReadOnlyCollection<IncomeMethodOptionDto> IncomeMethods { get; set; } = Array.Empty<IncomeMethodOptionDto>();
    public IReadOnlyCollection<FinancialAccountOptionDto> FinancialAccounts { get; set; } = Array.Empty<FinancialAccountOptionDto>();
}

public class CreateIncomeDto
{
    public IncomeType Type { get; set; }
    public Guid IncomeCategoryId { get; set; }
    [Required, StringLength(200)] public string Concept { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a 0.")] public decimal Amount { get; set; }
    [Range(0, double.MaxValue)] public decimal ReceivedAmount { get; set; }
    public DateOnly ScheduledDate { get; set; }
    public DateOnly? ActualDate { get; set; }
    public MovementStatus Status { get; set; } = MovementStatus.Pending;
    public bool IsRecurrent { get; set; }
    public Guid? IncomeMethodId { get; set; }
    public Guid? FinancialAccountId { get; set; }
    public string Tags { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public IncomeRecurrenceDto? Recurrence { get; set; }
}

public sealed class UpdateIncomeDto : CreateIncomeDto
{
    public bool IsActive { get; set; } = true;
}

public sealed class IncomeDto : CreateIncomeDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? IncomeMethodName { get; set; }
    public string? FinancialAccountName { get; set; }
}
