namespace Finances.Application.DTOs.Calendar;

public sealed class CalendarEventDto { public Guid Id { get; set; } public string Title { get; set; } = string.Empty; public string MovementType { get; set; } = string.Empty; public DateOnly Date { get; set; } public decimal Amount { get; set; } public string Status { get; set; } = string.Empty; public string Color { get; set; } = string.Empty; }
