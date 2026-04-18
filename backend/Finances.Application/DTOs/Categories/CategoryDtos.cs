namespace Finances.Application.DTOs.Categories;

public sealed class CreateCategoryDto { public string Name { get; set; } = string.Empty; public string Description { get; set; } = string.Empty; public string? Color { get; set; } public string? Icon { get; set; } public int DisplayOrder { get; set; } }
public sealed class IncomeCategoryDto { public Guid Id { get; set; } public string Name { get; set; } = string.Empty; public string Description { get; set; } = string.Empty; public string? Color { get; set; } public string? Icon { get; set; } public int DisplayOrder { get; set; } }
public sealed class ExpenseCategoryDto { public Guid Id { get; set; } public string Name { get; set; } = string.Empty; public string Description { get; set; } = string.Empty; public string? Color { get; set; } public string? Icon { get; set; } public int DisplayOrder { get; set; } }
