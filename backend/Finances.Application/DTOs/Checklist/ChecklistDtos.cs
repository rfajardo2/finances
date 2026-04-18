using Finances.Domain.Enums;

namespace Finances.Application.DTOs.Checklist;

public sealed class ChecklistItemDto
{
    public Guid Id { get; set; }
    public string SourceType { get; set; } = string.Empty;
    public Guid SourceId { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly? ActualDate { get; set; }
    public ChecklistStatus Status { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string Concept { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public sealed class UpdateChecklistStatusDto
{
    public ChecklistStatus Status { get; set; } = ChecklistStatus.Done;
    public string Notes { get; set; } = string.Empty;
    public DateOnly? RescheduledDate { get; set; }
    public decimal? Amount { get; set; }
    public DateOnly? ActualDate { get; set; }
    public bool IsFinalOccurrence { get; set; }
}

public sealed class CreateQuickChecklistItemDto
{
    public string SourceType { get; set; } = "Expense";
    public string Concept { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }
    public string Notes { get; set; } = string.Empty;
}
