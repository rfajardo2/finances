using Finances.Application.DTOs.Calendar;
using Finances.Application.DTOs.Categories;
using Finances.Application.DTOs.Checklist;
using Finances.Application.DTOs.Dashboard;
using Finances.Application.DTOs.Expenses;
using Finances.Application.DTOs.Incomes;
using Finances.Application.DTOs.Reports;
using Finances.Application.DTOs.Settings;
using Finances.Application.Interfaces.Repositories;
using Finances.Application.Interfaces.Services;
using Finances.Domain.Entities;
using Finances.Domain.Enums;
using Finances.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Finances.Infrastructure.Services;

public sealed class CategoryService(ICategoryRepository categoryRepository, ICurrentUserService currentUserService) : ICategoryService
{
    public async Task<IReadOnlyCollection<IncomeCategoryDto>> GetIncomeCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var categories = await categoryRepository.GetIncomeCategoriesAsync(current.UserId, current.Roles.Contains("Administrator"), cancellationToken);
        return categories.Select(x => new IncomeCategoryDto { Id = x.Id, Name = x.Name, Description = x.Description, Color = x.Color, Icon = x.Icon, DisplayOrder = x.DisplayOrder }).ToArray();
    }

    public async Task<IReadOnlyCollection<ExpenseCategoryDto>> GetExpenseCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var categories = await categoryRepository.GetExpenseCategoriesAsync(current.UserId, current.Roles.Contains("Administrator"), cancellationToken);
        return categories.Select(x => new ExpenseCategoryDto { Id = x.Id, Name = x.Name, Description = x.Description, Color = x.Color, Icon = x.Icon, DisplayOrder = x.DisplayOrder }).ToArray();
    }

    public async Task<IncomeCategoryDto> CreateIncomeCategoryAsync(CreateCategoryDto request, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var category = new IncomeCategory { OwnerUserId = current.UserId, Name = request.Name, Description = request.Description, Color = request.Color, Icon = request.Icon, DisplayOrder = request.DisplayOrder };
        await categoryRepository.AddIncomeCategoryAsync(category, cancellationToken);
        await categoryRepository.SaveChangesAsync(cancellationToken);
        return new IncomeCategoryDto { Id = category.Id, Name = category.Name, Description = category.Description, Color = category.Color, Icon = category.Icon, DisplayOrder = category.DisplayOrder };
    }

    public async Task<ExpenseCategoryDto> CreateExpenseCategoryAsync(CreateCategoryDto request, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var category = new ExpenseCategory { OwnerUserId = current.UserId, Name = request.Name, Description = request.Description, Color = request.Color, Icon = request.Icon, DisplayOrder = request.DisplayOrder };
        await categoryRepository.AddExpenseCategoryAsync(category, cancellationToken);
        await categoryRepository.SaveChangesAsync(cancellationToken);
        return new ExpenseCategoryDto { Id = category.Id, Name = category.Name, Description = category.Description, Color = category.Color, Icon = category.Icon, DisplayOrder = category.DisplayOrder };
    }
}

public sealed class IncomeService(IIncomeRepository incomeRepository, ICurrentUserService currentUserService, ICategoryRepository categoryRepository, FinancesDbContext dbContext) : IIncomeService
{
    public async Task<IReadOnlyCollection<IncomeDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var incomes = await incomeRepository.GetByUserAsync(current.UserId, cancellationToken);
        return incomes.Select(MapIncome).ToArray();
    }

    public async Task<IncomeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var income = await incomeRepository.GetByIdAsync(id, current.UserId, current.Roles.Contains("Administrator"), cancellationToken);
        return income is null ? null : MapIncome(income);
    }

    public async Task<IncomeOptionsDto> GetOptionsAsync(CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var accounts = await dbContext.FinancialAccounts.Where(x => x.UserId == current.UserId && !x.IsDeleted).OrderBy(x => x.Name).ToListAsync(cancellationToken);
        if (accounts.Count == 0)
        {
            var user = await dbContext.Users.FirstAsync(x => x.Id == current.UserId, cancellationToken);
            var defaultAccount = new FinancialAccount { UserId = current.UserId, Name = "Cuenta principal", AccountType = "Cashflow", CurrencyCode = user.PreferredCurrency };
            await dbContext.FinancialAccounts.AddAsync(defaultAccount, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            accounts.Add(defaultAccount);
        }

        var methods = await dbContext.IncomeMethods.Where(x => !x.IsDeleted).OrderBy(x => x.Name).ToListAsync(cancellationToken);
        return new IncomeOptionsDto
        {
            IncomeMethods = methods.Select(x => new IncomeMethodOptionDto { Id = x.Id, Name = x.Name }).ToArray(),
            FinancialAccounts = accounts.Select(x => new FinancialAccountOptionDto { Id = x.Id, Name = x.Name, AccountType = x.AccountType }).ToArray()
        };
    }

    public async Task<IncomeDto> CreateAsync(CreateIncomeDto request, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var category = await categoryRepository.GetIncomeCategoryAsync(request.IncomeCategoryId, current.UserId, current.Roles.Contains("Administrator"), cancellationToken) ?? throw new InvalidOperationException("Categoría inválida.");
        var income = new Income();
        await ApplyIncomeAsync(income, request, current.UserId, category, cancellationToken);
        await incomeRepository.AddAsync(income, cancellationToken);
        await incomeRepository.SaveChangesAsync(cancellationToken);
        return MapIncome(income);
    }

    public async Task<IncomeDto?> UpdateAsync(Guid id, UpdateIncomeDto request, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var income = await incomeRepository.GetByIdAsync(id, current.UserId, current.Roles.Contains("Administrator"), cancellationToken);
        if (income is null) return null;
        var category = await categoryRepository.GetIncomeCategoryAsync(request.IncomeCategoryId, current.UserId, current.Roles.Contains("Administrator"), cancellationToken) ?? throw new InvalidOperationException("Categoría inválida.");
        await ApplyIncomeAsync(income, request, income.UserId, category, cancellationToken);
        income.IsActive = request.IsActive;
        await ResetPendingChecklistItemsAsync("Income", income.Id, current.UserId, cancellationToken);
        await incomeRepository.SaveChangesAsync(cancellationToken);
        return MapIncome(income);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var income = await incomeRepository.GetByIdAsync(id, current.UserId, current.Roles.Contains("Administrator"), cancellationToken);
        if (income is null)
        {
            return false;
        }

        income.IsDeleted = true;
        income.IsActive = false;
        income.IsRecurrent = false;
        income.UpdatedAt = DateTime.UtcNow;
        income.UpdatedBy = current.UserId;

        if (income.RecurrenceRule is not null)
        {
            income.RecurrenceRule.IsDeleted = true;
            income.RecurrenceRule.IsActive = false;
            income.RecurrenceRule.IncludeInCalendar = false;
            income.RecurrenceRule.IncludeInChecklist = false;
            income.RecurrenceRule.AutoGeneratePendingOccurrences = false;
            income.RecurrenceRule.UpdatedAt = DateTime.UtcNow;
            income.RecurrenceRule.UpdatedBy = current.UserId;
        }

        await RemoveChecklistItemsAsync("Income", income.Id, income.UserId, cancellationToken);
        await incomeRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task RemoveChecklistItemsAsync(string sourceType, Guid sourceId, Guid userId, CancellationToken cancellationToken)
    {
        var checklistItems = await dbContext.ChecklistItems
            .Where(x => x.UserId == userId && !x.IsDeleted && x.SourceType == sourceType && x.SourceId == sourceId)
            .ToListAsync(cancellationToken);

        foreach (var item in checklistItems)
        {
            item.IsDeleted = true;
            item.IsActive = false;
            item.UpdatedAt = DateTime.UtcNow;
            item.UpdatedBy = userId;
        }
    }

    private async Task ResetPendingChecklistItemsAsync(string sourceType, Guid sourceId, Guid userId, CancellationToken cancellationToken)
    {
        var pendingItems = await dbContext.ChecklistItems
            .Where(x => x.UserId == userId && !x.IsDeleted && x.SourceType == sourceType && x.SourceId == sourceId && x.Status != ChecklistStatus.Done)
            .ToListAsync(cancellationToken);

        foreach (var item in pendingItems)
        {
            item.IsDeleted = true;
            item.IsActive = false;
            item.UpdatedAt = DateTime.UtcNow;
            item.UpdatedBy = userId;
        }
    }

    private async Task ApplyIncomeAsync(Income income, CreateIncomeDto request, Guid userId, IncomeCategory category, CancellationToken cancellationToken)
    {
        income.UserId = userId;
        income.Type = request.Type;
        income.IncomeCategoryId = request.IncomeCategoryId;
        income.Concept = request.Concept.Trim();
        income.Description = request.Description.Trim();
        income.Amount = request.Amount;
        income.ReceivedAmount = request.ReceivedAmount;
        income.ScheduledDate = request.ScheduledDate;
        income.ActualDate = request.ActualDate;
        income.Status = request.Status;
        income.IsRecurrent = request.IsRecurrent || request.Type == IncomeType.Recurrent;
        income.IncomeMethodId = request.IncomeMethodId;
        income.FinancialAccountId = request.FinancialAccountId;
        income.Tags = request.Tags.Trim();
        income.Notes = request.Notes.Trim();
        income.IncomeCategory = category;

        if (income.IsRecurrent && request.Recurrence is not null && request.Recurrence.IsEnabled)
        {
            var rule = income.RecurrenceRuleId.HasValue
                ? await dbContext.RecurrenceRules.FirstOrDefaultAsync(x => x.Id == income.RecurrenceRuleId.Value, cancellationToken) ?? new RecurrenceRule { UserId = userId, SourceType = "Income" }
                : new RecurrenceRule { UserId = userId, SourceType = "Income" };

            rule.IsActive = request.Recurrence.IsEnabled;
            rule.Frequency = request.Recurrence.Frequency;
            rule.Interval = Math.Max(1, request.Recurrence.Interval);
            rule.StartDate = request.Recurrence.StartDate;
            rule.EndDate = request.Recurrence.EndDate;
            rule.DayOfMonth = request.Recurrence.DayOfMonth;
            rule.DaysOfWeek = request.Recurrence.DaysOfWeek;
            rule.ExecutionRule = request.Recurrence.ExecutionRule;
            rule.CustomIntervalUnit = request.Recurrence.CustomIntervalUnit;
            rule.AutoGeneratePendingOccurrences = request.Recurrence.AutoGeneratePendingOccurrences;
            rule.IncludeInCalendar = request.Recurrence.IncludeInCalendar;
            rule.IncludeInChecklist = request.Recurrence.IncludeInChecklist;
            rule.GenerateNotification = request.Recurrence.GenerateNotification;

            if (rule.Id == Guid.Empty) rule.Id = Guid.NewGuid();
            if (income.RecurrenceRuleId is null) await dbContext.RecurrenceRules.AddAsync(rule, cancellationToken);
            income.RecurrenceRule = rule;
            income.RecurrenceRuleId = rule.Id;
        }
        else if (income.RecurrenceRuleId.HasValue)
        {
            var rule = await dbContext.RecurrenceRules.FirstOrDefaultAsync(x => x.Id == income.RecurrenceRuleId.Value, cancellationToken);
            if (rule is not null)
            {
                rule.IsActive = false;
                rule.IsDeleted = true;
            }
            income.RecurrenceRule = null;
            income.RecurrenceRuleId = null;
        }
    }

    private static IncomeDto MapIncome(Income income) => new()
    {
        Id = income.Id,
        UserId = income.UserId,
        Type = income.Type,
        IncomeCategoryId = income.IncomeCategoryId,
        Concept = income.Concept,
        Description = income.Description,
        Amount = income.Amount,
        ReceivedAmount = income.ReceivedAmount,
        ScheduledDate = income.ScheduledDate,
        ActualDate = income.ActualDate,
        Status = income.Status,
        IsRecurrent = income.IsRecurrent,
        IncomeMethodId = income.IncomeMethodId,
        FinancialAccountId = income.FinancialAccountId,
        Tags = income.Tags,
        Notes = income.Notes,
        CategoryName = income.IncomeCategory.Name,
        IncomeMethodName = income.IncomeMethod?.Name,
        FinancialAccountName = income.FinancialAccount?.Name,
        Recurrence = income.RecurrenceRule is null ? null : new IncomeRecurrenceDto
        {
            IsEnabled = income.RecurrenceRule.IsActive,
            Frequency = income.RecurrenceRule.Frequency,
            Interval = income.RecurrenceRule.Interval,
            StartDate = income.RecurrenceRule.StartDate,
            EndDate = income.RecurrenceRule.EndDate,
            DayOfMonth = income.RecurrenceRule.DayOfMonth,
            DaysOfWeek = income.RecurrenceRule.DaysOfWeek,
            ExecutionRule = income.RecurrenceRule.ExecutionRule,
            CustomIntervalUnit = income.RecurrenceRule.CustomIntervalUnit,
            AutoGeneratePendingOccurrences = income.RecurrenceRule.AutoGeneratePendingOccurrences,
            IncludeInCalendar = income.RecurrenceRule.IncludeInCalendar,
            IncludeInChecklist = income.RecurrenceRule.IncludeInChecklist,
            GenerateNotification = income.RecurrenceRule.GenerateNotification
        }
    };
}

public sealed class ExpenseService(IExpenseRepository expenseRepository, ICurrentUserService currentUserService, ICategoryRepository categoryRepository, FinancesDbContext dbContext) : IExpenseService
{
    public async Task<IReadOnlyCollection<ExpenseDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var expenses = await expenseRepository.GetByUserAsync(current.UserId, cancellationToken);
        return expenses.Select(MapExpense).ToArray();
    }

    public async Task<ExpenseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var expense = await expenseRepository.GetByIdAsync(id, current.UserId, current.Roles.Contains("Administrator"), cancellationToken);
        return expense is null ? null : MapExpense(expense);
    }

    public async Task<ExpenseOptionsDto> GetOptionsAsync(CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var accounts = await dbContext.FinancialAccounts.Where(x => x.UserId == current.UserId && !x.IsDeleted).OrderBy(x => x.Name).ToListAsync(cancellationToken);
        if (accounts.Count == 0)
        {
            var user = await dbContext.Users.FirstAsync(x => x.Id == current.UserId, cancellationToken);
            var defaultAccount = new FinancialAccount { UserId = current.UserId, Name = "Cuenta principal", AccountType = "Cashflow", CurrencyCode = user.PreferredCurrency };
            await dbContext.FinancialAccounts.AddAsync(defaultAccount, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            accounts.Add(defaultAccount);
        }

        var methods = await dbContext.PaymentMethods.Where(x => !x.IsDeleted).OrderBy(x => x.Name).ToListAsync(cancellationToken);
        return new ExpenseOptionsDto
        {
            PaymentMethods = methods.Select(x => new PaymentMethodOptionDto { Id = x.Id, Name = x.Name }).ToArray(),
            FinancialAccounts = accounts.Select(x => new ExpenseFinancialAccountOptionDto { Id = x.Id, Name = x.Name, AccountType = x.AccountType }).ToArray()
        };
    }

    public async Task<ExpenseDto> CreateAsync(CreateExpenseDto request, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var category = await categoryRepository.GetExpenseCategoryAsync(request.ExpenseCategoryId, current.UserId, current.Roles.Contains("Administrator"), cancellationToken) ?? throw new InvalidOperationException("Categoría inválida.");
        var expense = new Expense();
        await ApplyExpenseAsync(expense, request, current.UserId, category, cancellationToken);
        await expenseRepository.AddAsync(expense, cancellationToken);
        await expenseRepository.SaveChangesAsync(cancellationToken);
        return MapExpense(expense);
    }

    public async Task<ExpenseDto?> UpdateAsync(Guid id, UpdateExpenseDto request, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var expense = await expenseRepository.GetByIdAsync(id, current.UserId, current.Roles.Contains("Administrator"), cancellationToken);
        if (expense is null) return null;
        var category = await categoryRepository.GetExpenseCategoryAsync(request.ExpenseCategoryId, current.UserId, current.Roles.Contains("Administrator"), cancellationToken) ?? throw new InvalidOperationException("Categoría inválida.");
        await ApplyExpenseAsync(expense, request, expense.UserId, category, cancellationToken);
        expense.IsActive = request.IsActive;
        await ResetPendingChecklistItemsAsync("Expense", expense.Id, current.UserId, cancellationToken);
        await expenseRepository.SaveChangesAsync(cancellationToken);
        return MapExpense(expense);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var expense = await expenseRepository.GetByIdAsync(id, current.UserId, current.Roles.Contains("Administrator"), cancellationToken);
        if (expense is null)
        {
            return false;
        }

        expense.IsDeleted = true;
        expense.IsActive = false;
        expense.IsRecurrent = false;
        expense.UpdatedAt = DateTime.UtcNow;
        expense.UpdatedBy = current.UserId;

        if (expense.RecurrenceRule is not null)
        {
            expense.RecurrenceRule.IsDeleted = true;
            expense.RecurrenceRule.IsActive = false;
            expense.RecurrenceRule.IncludeInCalendar = false;
            expense.RecurrenceRule.IncludeInChecklist = false;
            expense.RecurrenceRule.AutoGeneratePendingOccurrences = false;
            expense.RecurrenceRule.UpdatedAt = DateTime.UtcNow;
            expense.RecurrenceRule.UpdatedBy = current.UserId;
        }

        await RemoveChecklistItemsAsync("Expense", expense.Id, expense.UserId, cancellationToken);
        await expenseRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task RemoveChecklistItemsAsync(string sourceType, Guid sourceId, Guid userId, CancellationToken cancellationToken)
    {
        var checklistItems = await dbContext.ChecklistItems
            .Where(x => x.UserId == userId && !x.IsDeleted && x.SourceType == sourceType && x.SourceId == sourceId)
            .ToListAsync(cancellationToken);

        foreach (var item in checklistItems)
        {
            item.IsDeleted = true;
            item.IsActive = false;
            item.UpdatedAt = DateTime.UtcNow;
            item.UpdatedBy = userId;
        }
    }

    private async Task ResetPendingChecklistItemsAsync(string sourceType, Guid sourceId, Guid userId, CancellationToken cancellationToken)
    {
        var pendingItems = await dbContext.ChecklistItems
            .Where(x => x.UserId == userId && !x.IsDeleted && x.SourceType == sourceType && x.SourceId == sourceId && x.Status != ChecklistStatus.Done)
            .ToListAsync(cancellationToken);

        foreach (var item in pendingItems)
        {
            item.IsDeleted = true;
            item.IsActive = false;
            item.UpdatedAt = DateTime.UtcNow;
            item.UpdatedBy = userId;
        }
    }

    private async Task ApplyExpenseAsync(Expense expense, CreateExpenseDto request, Guid userId, ExpenseCategory category, CancellationToken cancellationToken)
    {
        expense.UserId = userId;
        expense.Type = request.Type;
        expense.ExpenseCategoryId = request.ExpenseCategoryId;
        expense.ExpenseSubcategoryId = request.ExpenseSubcategoryId;
        expense.Concept = request.Concept.Trim();
        expense.Description = request.Description.Trim();
        expense.Amount = request.Amount;
        expense.PaidAmount = request.PaidAmount;
        expense.ScheduledDate = request.ScheduledDate;
        expense.ActualDate = request.ActualDate;
        expense.Status = request.Status;
        expense.Priority = request.Priority;
        expense.IsRecurrent = request.IsRecurrent || request.Type == ExpenseType.Recurrent;
        expense.PaymentMethodId = request.PaymentMethodId;
        expense.FinancialAccountId = request.FinancialAccountId;
        expense.Tags = request.Tags.Trim();
        expense.Notes = request.Notes.Trim();
        expense.ExpenseCategory = category;

        if (expense.IsRecurrent && request.Recurrence is not null && request.Recurrence.IsEnabled)
        {
            var rule = expense.RecurrenceRuleId.HasValue
                ? await dbContext.RecurrenceRules.FirstOrDefaultAsync(x => x.Id == expense.RecurrenceRuleId.Value, cancellationToken) ?? new RecurrenceRule { UserId = userId, SourceType = "Expense" }
                : new RecurrenceRule { UserId = userId, SourceType = "Expense" };

            rule.IsActive = request.Recurrence.IsEnabled;
            rule.Frequency = request.Recurrence.Frequency;
            rule.Interval = Math.Max(1, request.Recurrence.Interval);
            rule.StartDate = request.Recurrence.StartDate;
            rule.EndDate = request.Recurrence.EndDate;
            rule.DayOfMonth = request.Recurrence.DayOfMonth;
            rule.DaysOfWeek = request.Recurrence.DaysOfWeek;
            rule.ExecutionRule = request.Recurrence.ExecutionRule;
            rule.CustomIntervalUnit = request.Recurrence.CustomIntervalUnit;
            rule.AutoGeneratePendingOccurrences = request.Recurrence.AutoGeneratePendingOccurrences;
            rule.IncludeInCalendar = request.Recurrence.IncludeInCalendar;
            rule.IncludeInChecklist = request.Recurrence.IncludeInChecklist;
            rule.GenerateNotification = request.Recurrence.GenerateNotification;

            if (rule.Id == Guid.Empty) rule.Id = Guid.NewGuid();
            if (expense.RecurrenceRuleId is null) await dbContext.RecurrenceRules.AddAsync(rule, cancellationToken);
            expense.RecurrenceRule = rule;
            expense.RecurrenceRuleId = rule.Id;
        }
        else if (expense.RecurrenceRuleId.HasValue)
        {
            var rule = await dbContext.RecurrenceRules.FirstOrDefaultAsync(x => x.Id == expense.RecurrenceRuleId.Value, cancellationToken);
            if (rule is not null)
            {
                rule.IsActive = false;
                rule.IsDeleted = true;
            }
            expense.RecurrenceRule = null;
            expense.RecurrenceRuleId = null;
        }
    }

    private static ExpenseDto MapExpense(Expense expense) => new()
    {
        Id = expense.Id,
        UserId = expense.UserId,
        Type = expense.Type,
        ExpenseCategoryId = expense.ExpenseCategoryId,
        ExpenseSubcategoryId = expense.ExpenseSubcategoryId,
        Concept = expense.Concept,
        Description = expense.Description,
        Amount = expense.Amount,
        PaidAmount = expense.PaidAmount,
        ScheduledDate = expense.ScheduledDate,
        ActualDate = expense.ActualDate,
        Status = expense.Status,
        Priority = expense.Priority,
        IsRecurrent = expense.IsRecurrent,
        PaymentMethodId = expense.PaymentMethodId,
        FinancialAccountId = expense.FinancialAccountId,
        Tags = expense.Tags,
        Notes = expense.Notes,
        CategoryName = expense.ExpenseCategory.Name,
        SubcategoryName = expense.ExpenseSubcategory?.Name,
        PaymentMethodName = expense.PaymentMethod?.Name,
        FinancialAccountName = expense.FinancialAccount?.Name,
        Recurrence = expense.RecurrenceRule is null ? null : new ExpenseRecurrenceDto
        {
            IsEnabled = expense.RecurrenceRule.IsActive,
            Frequency = expense.RecurrenceRule.Frequency,
            Interval = expense.RecurrenceRule.Interval,
            StartDate = expense.RecurrenceRule.StartDate,
            EndDate = expense.RecurrenceRule.EndDate,
            DayOfMonth = expense.RecurrenceRule.DayOfMonth,
            DaysOfWeek = expense.RecurrenceRule.DaysOfWeek,
            ExecutionRule = expense.RecurrenceRule.ExecutionRule,
            CustomIntervalUnit = expense.RecurrenceRule.CustomIntervalUnit,
            AutoGeneratePendingOccurrences = expense.RecurrenceRule.AutoGeneratePendingOccurrences,
            IncludeInCalendar = expense.RecurrenceRule.IncludeInCalendar,
            IncludeInChecklist = expense.RecurrenceRule.IncludeInChecklist,
            GenerateNotification = expense.RecurrenceRule.GenerateNotification
        }
    };
}

public sealed class DashboardService(FinancesDbContext dbContext, ICurrentUserService currentUserService, IIncomeRepository incomeRepository) : IDashboardService
{
    public async Task<DashboardSummaryDto> GetSummaryAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var start = from ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var end = to ?? start.AddMonths(1).AddDays(-1);
        var periodDays = Math.Max(1, end.DayNumber - start.DayNumber + 1);
        var previousStart = start.AddDays(-periodDays);
        var previousEnd = start.AddDays(-1);
        var nextStart = end.AddDays(1);
        var nextEnd = end.AddDays(periodDays);
        var incomes = await incomeRepository.GetProjectedByUserAsync(current.UserId, cancellationToken);
        var projectedIncomes = RecurrenceProjection.Expand(incomes, start, end).ToArray();
        var expenses = await dbContext.Expenses.Where(x => x.UserId == current.UserId && !x.IsDeleted && x.ScheduledDate >= start && x.ScheduledDate <= end).ToListAsync(cancellationToken);
        var checklistItems = await dbContext.ChecklistItems
            .Where(x => x.UserId == current.UserId && !x.IsDeleted && x.DueDate >= start.AddMonths(-1) && x.DueDate <= end.AddMonths(1))
            .ToListAsync(cancellationToken);
        var incomeAmountLookup = incomes.ToDictionary(x => x.Id, x => x.ReceivedAmount > 0 ? x.ReceivedAmount : x.Amount);
        var checklistExpenseIds = checklistItems
            .Where(x => x.SourceType == "Expense")
            .Select(x => x.SourceId)
            .Distinct()
            .ToArray();
        var expenseAmountLookup = await dbContext.Expenses
            .Where(x => checklistExpenseIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.PaidAmount > 0 ? x.PaidAmount : x.Amount, cancellationToken);
        var mappedChecklistItems = checklistItems
            .Select(x => MapDashboardChecklistItem(x, incomeAmountLookup, expenseAmountLookup))
            .ToArray();
        var confirmedItems = mappedChecklistItems
            .Where(x => x.Status == ChecklistStatus.Done && x.DueDate >= start && x.DueDate <= end)
            .ToArray();
        var budgetedItems = mappedChecklistItems
            .Where(x => x.Status != ChecklistStatus.Done && x.DueDate >= start && x.DueDate <= end)
            .ToArray();
        var confirmedIncome = confirmedItems.Where(x => x.SourceType == "Income").Sum(x => x.Amount);
        var confirmedExpense = confirmedItems.Where(x => x.SourceType == "Expense").Sum(x => x.Amount);
        var budgetedIncome = budgetedItems.Where(x => x.SourceType == "Income").Sum(x => x.Amount);
        var budgetedExpense = budgetedItems.Where(x => x.SourceType == "Expense").Sum(x => x.Amount);
        var projectedIncomeBudget = projectedIncomes
            .Where(x => !confirmedItems.Any(done => done.SourceType == "Income" && done.SourceId == x.SourceId && done.DueDate == x.Date))
            .Sum(x => x.Amount);
        var projectedExpenseBudget = expenses
            .Where(x => !confirmedItems.Any(done => done.SourceType == "Expense" && done.SourceId == x.Id && done.DueDate == x.ScheduledDate))
            .Sum(x => x.Amount);
        budgetedIncome = Math.Max(budgetedIncome, projectedIncomeBudget);
        budgetedExpense = Math.Max(budgetedExpense, projectedExpenseBudget);
        var budgetedUpcomingIncomes = projectedIncomes
            .Where(x => !confirmedItems.Any(done => done.SourceType == "Income" && done.SourceId == x.SourceId && done.DueDate == x.Date))
            .Select(x => new UpcomingMovementDto { Id = x.SourceId, MovementType = "Income", Concept = x.Concept, Amount = x.Amount, ScheduledDate = x.Date, Status = "Budgeted" });
        var budgetedUpcomingExpenses = expenses
            .Where(x => !confirmedItems.Any(done => done.SourceType == "Expense" && done.SourceId == x.Id && done.DueDate == x.ScheduledDate))
            .Select(x => new UpcomingMovementDto { Id = x.Id, MovementType = "Expense", Concept = x.Concept, Amount = x.Amount, ScheduledDate = x.ScheduledDate, Status = "Budgeted" });
        var movementDetails = mappedChecklistItems
            .Where(x => x.DueDate >= start && x.DueDate <= end)
            .OrderByDescending(x => x.DueDate)
            .ThenBy(x => x.SourceType)
            .Select(x => new DashboardMovementDetailDto
            {
                Id = x.Id,
                MovementType = x.SourceType,
                Concept = x.Concept,
                ScheduledDate = x.DueDate,
                ActualDate = x.ActualDate,
                Amount = x.Amount,
                Status = x.Status == ChecklistStatus.Done ? "Confirmed" : "Budgeted",
                Notes = x.Note
            })
            .ToArray();
        var previousCard = await BuildPeriodCardAsync("previous", "Periodo anterior", "Mismo rango calculado hacia atras.", previousStart, previousEnd, false, cancellationToken);
        var currentCard = new DashboardPeriodCardDto
        {
            Kind = "current",
            Title = "Periodo actual",
            Subtitle = "Rango seleccionado confirmado por checklist.",
            From = start,
            To = end,
            Income = confirmedIncome,
            Expense = confirmedExpense,
            Balance = confirmedIncome - confirmedExpense,
            PendingIncome = budgetedIncome,
            PendingExpense = budgetedExpense
        };
        var projectedCard = await BuildPeriodCardAsync("projected", "Periodo estimado", "Mismo rango proyectado hacia adelante.", nextStart, nextEnd, true, cancellationToken);
        return new DashboardSummaryDto
        {
            TotalIncome = confirmedIncome,
            TotalExpense = confirmedExpense,
            NetBalance = confirmedIncome - confirmedExpense,
            PendingIncome = budgetedIncome,
            PendingExpense = budgetedExpense,
            Savings = confirmedIncome - confirmedExpense,
            PeriodCards = [previousCard, currentCard, projectedCard],
            Kpis = [new KpiCardDto { Title = "Ingresos confirmados", Value = confirmedIncome.ToString("C"), Variant = "success" }, new KpiCardDto { Title = "Egresos confirmados", Value = confirmedExpense.ToString("C"), Variant = "danger" }, new KpiCardDto { Title = "Balance confirmado", Value = (confirmedIncome - confirmedExpense).ToString("C"), Variant = "info" }],
            MonthlyTrend = BuildConfirmedTrend(mappedChecklistItems),
            UpcomingMovements = budgetedUpcomingIncomes.Concat(budgetedUpcomingExpenses).OrderBy(x => x.ScheduledDate).Take(10).ToArray(),
            MovementDetails = movementDetails
        };
    }

    private async Task<DashboardPeriodCardDto> BuildPeriodCardAsync(string kind, string title, string subtitle, DateOnly from, DateOnly to, bool projected, CancellationToken cancellationToken)
    {
        var current = currentUserService.GetCurrentUser();
        var incomes = await incomeRepository.GetProjectedByUserAsync(current.UserId, cancellationToken);
        var projectedIncomes = RecurrenceProjection.Expand(incomes, from, to).ToArray();
        var expenses = await dbContext.Expenses.Where(x => x.UserId == current.UserId && !x.IsDeleted && x.ScheduledDate >= from && x.ScheduledDate <= to).ToListAsync(cancellationToken);
        var checklistItems = await dbContext.ChecklistItems
            .Where(x => x.UserId == current.UserId && !x.IsDeleted && x.DueDate >= from && x.DueDate <= to)
            .ToListAsync(cancellationToken);
        var incomeAmountLookup = incomes.ToDictionary(x => x.Id, x => x.ReceivedAmount > 0 ? x.ReceivedAmount : x.Amount);
        var checklistExpenseIds = checklistItems
            .Where(x => x.SourceType == "Expense")
            .Select(x => x.SourceId)
            .Distinct()
            .ToArray();
        var expenseAmountLookup = await dbContext.Expenses
            .Where(x => checklistExpenseIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.PaidAmount > 0 ? x.PaidAmount : x.Amount, cancellationToken);
        var mappedChecklistItems = checklistItems
            .Select(x => MapDashboardChecklistItem(x, incomeAmountLookup, expenseAmountLookup))
            .ToArray();
        var confirmedItems = mappedChecklistItems
            .Where(x => x.Status == ChecklistStatus.Done && x.DueDate >= from && x.DueDate <= to)
            .ToArray();
        var budgetedItems = mappedChecklistItems
            .Where(x => x.Status != ChecklistStatus.Done && x.DueDate >= from && x.DueDate <= to)
            .ToArray();
        var confirmedIncome = confirmedItems.Where(x => x.SourceType == "Income").Sum(x => x.Amount);
        var confirmedExpense = confirmedItems.Where(x => x.SourceType == "Expense").Sum(x => x.Amount);
        var projectedIncomeBudget = projectedIncomes
            .Where(x => !confirmedItems.Any(done => done.SourceType == "Income" && done.SourceId == x.SourceId && done.DueDate == x.Date))
            .Sum(x => x.Amount);
        var projectedExpenseBudget = expenses
            .Where(x => !confirmedItems.Any(done => done.SourceType == "Expense" && done.SourceId == x.Id && done.DueDate == x.ScheduledDate))
            .Sum(x => x.Amount);
        var budgetedIncome = Math.Max(budgetedItems.Where(x => x.SourceType == "Income").Sum(x => x.Amount), projectedIncomeBudget);
        var budgetedExpense = Math.Max(budgetedItems.Where(x => x.SourceType == "Expense").Sum(x => x.Amount), projectedExpenseBudget);
        var cardIncome = projected ? budgetedIncome : confirmedIncome;
        var cardExpense = projected ? budgetedExpense : confirmedExpense;

        return new DashboardPeriodCardDto
        {
            Kind = kind,
            Title = title,
            Subtitle = subtitle,
            From = from,
            To = to,
            Income = cardIncome,
            Expense = cardExpense,
            Balance = cardIncome - cardExpense,
            PendingIncome = budgetedIncome,
            PendingExpense = budgetedExpense,
            IsProjected = projected
        };
    }

    private static IReadOnlyCollection<ChartPointDto> BuildConfirmedTrend(IReadOnlyCollection<DashboardChecklistItem> checklistItems)
        => Enumerable.Range(0, 6).Select(offset =>
        {
            var dt = DateTime.UtcNow.AddMonths(-5 + offset);
            var monthStart = new DateOnly(dt.Year, dt.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            var items = checklistItems.Where(x => x.Status == ChecklistStatus.Done && x.DueDate >= monthStart && x.DueDate <= monthEnd).ToArray();
            return new ChartPointDto
            {
                Label = dt.ToString("MMM yyyy"),
                Income = items.Where(x => x.SourceType == "Income").Sum(x => x.Amount),
                Expense = items.Where(x => x.SourceType == "Expense").Sum(x => x.Amount)
            };
        }).ToArray();

    private static DashboardChecklistItem MapDashboardChecklistItem(ChecklistItem item, IReadOnlyDictionary<Guid, decimal> incomeAmountLookup, IReadOnlyDictionary<Guid, decimal> expenseAmountLookup)
    {
        var payload = ParseDashboardChecklistNotes(item.Notes);
        var fallbackAmount = item.SourceType == "Income"
            ? incomeAmountLookup.GetValueOrDefault(item.SourceId)
            : expenseAmountLookup.GetValueOrDefault(item.SourceId);
        return new DashboardChecklistItem
        {
            Id = item.Id,
            SourceType = item.SourceType,
            SourceId = item.SourceId,
            Concept = payload.Concept ?? item.Notes,
            Note = payload.Note ?? string.Empty,
            DueDate = item.DueDate,
            ActualDate = payload.ActualDate,
            EffectiveDate = payload.ActualDate ?? item.DueDate,
            Status = item.Status,
            Amount = payload.Amount ?? fallbackAmount
        };
    }

    private static DashboardChecklistNotePayload ParseDashboardChecklistNotes(string notes)
    {
        if (string.IsNullOrWhiteSpace(notes))
        {
            return new DashboardChecklistNotePayload();
        }

        var trimmed = notes.Trim();
        if (trimmed.StartsWith("{"))
        {
            try
            {
                return JsonSerializer.Deserialize<DashboardChecklistNotePayload>(trimmed) ?? new DashboardChecklistNotePayload();
            }
            catch
            {
            }
        }

        return new DashboardChecklistNotePayload();
    }

    private sealed class DashboardChecklistItem
    {
        public string SourceType { get; init; } = string.Empty;
        public Guid Id { get; init; }
        public Guid SourceId { get; init; }
        public string Concept { get; init; } = string.Empty;
        public string Note { get; init; } = string.Empty;
        public DateOnly DueDate { get; init; }
        public DateOnly? ActualDate { get; init; }
        public DateOnly EffectiveDate { get; init; }
        public ChecklistStatus Status { get; init; }
        public decimal Amount { get; init; }
    }

    private sealed class DashboardChecklistNotePayload
    {
        public decimal? Amount { get; set; }
        public DateOnly? ActualDate { get; set; }
        public string? Concept { get; set; }
        public string? Note { get; set; }
    }
}

public sealed class ReportService(FinancesDbContext dbContext, ICurrentUserService currentUserService, IIncomeRepository incomeRepository) : IReportService
{
    public async Task<FinancialReportDto> GetFinancialReportAsync(ReportFilterDto filter, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var incomes = await incomeRepository.GetProjectedByUserAsync(current.UserId, cancellationToken);
        var projectedIncomeRows = RecurrenceProjection.Expand(incomes, filter.From, filter.To).ToArray();
        var expenses = await dbContext.Expenses.Include(x => x.ExpenseCategory).Where(x => x.UserId == current.UserId && !x.IsDeleted && x.ScheduledDate >= filter.From && x.ScheduledDate <= filter.To).ToListAsync(cancellationToken);
        return new FinancialReportDto
        {
            TotalIncome = projectedIncomeRows.Sum(x => x.Amount),
            TotalExpense = expenses.Sum(x => x.Amount),
            NetBalance = projectedIncomeRows.Sum(x => x.Amount) - expenses.Sum(x => x.Amount),
            IncomeRows = projectedIncomeRows.GroupBy(x => x.CategoryName).Select(x => new ReportRowDto { Category = x.Key, Amount = x.Sum(y => y.Amount) }).ToArray(),
            ExpenseRows = expenses.GroupBy(x => x.ExpenseCategory.Name).Select(x => new ReportRowDto { Category = x.Key, Amount = x.Sum(y => y.Amount) }).ToArray()
        };
    }
}

public sealed class CalendarService(FinancesDbContext dbContext, ICurrentUserService currentUserService, IIncomeRepository incomeRepository) : ICalendarService
{
    public async Task<IReadOnlyCollection<CalendarEventDto>> GetEventsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var incomes = await incomeRepository.GetProjectedByUserAsync(current.UserId, cancellationToken);
        var incomeEvents = RecurrenceProjection.Expand(incomes, from, to)
            .Where(x => x.IncludeInCalendar)
            .Select(x => new CalendarEventDto { Id = x.SourceId, Title = x.Concept, MovementType = "Income", Date = x.Date, Amount = x.Amount, Status = x.Status.ToString(), Color = x.Color })
            .ToList();
        var expenseEvents = await dbContext.Expenses.Where(x => x.UserId == current.UserId && !x.IsDeleted && x.ScheduledDate >= from && x.ScheduledDate <= to).Select(x => new CalendarEventDto { Id = x.Id, Title = x.Concept, MovementType = "Expense", Date = x.ScheduledDate, Amount = x.Amount, Status = x.Status.ToString(), Color = "#dc2626" }).ToListAsync(cancellationToken);
        return incomeEvents.Concat(expenseEvents).OrderBy(x => x.Date).ToArray();
    }
}

public sealed class ChecklistService(FinancesDbContext dbContext, ICurrentUserService currentUserService, IIncomeRepository incomeRepository) : IChecklistService
{
    public async Task<IReadOnlyCollection<ChecklistItemDto>> GetPendingAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var rangeStart = from ?? new DateOnly(now.Year, now.Month, 1);
        var rangeEnd = to ?? rangeStart.AddMonths(1).AddDays(-1);
        if (rangeEnd < rangeStart)
        {
            (rangeStart, rangeEnd) = (rangeEnd, rangeStart);
        }

        var existingItems = await dbContext.ChecklistItems
            .Where(x => x.UserId == current.UserId && !x.IsDeleted && x.DueDate >= rangeStart && x.DueDate <= rangeEnd)
            .ToListAsync(cancellationToken);

        var newItems = new List<ChecklistItem>();

        var incomes = await incomeRepository.GetProjectedByUserAsync(current.UserId, cancellationToken);
        var dueIncomes = RecurrenceProjection.Expand(incomes, rangeStart, rangeEnd)
            .Where(x => x.IncludeInChecklist)
            .ToList();

        foreach (var income in dueIncomes)
        {
            if (existingItems.Any(x => x.SourceType == "Income" && x.SourceId == income.SourceId && x.DueDate == income.Date)) continue;
            newItems.Add(new ChecklistItem { UserId = current.UserId, SourceType = "Income", SourceId = income.SourceId, DueDate = income.Date, Notes = SerializeChecklistNotes(income.Concept, income.Amount, null, null) });
        }

        var expenses = await dbContext.Expenses.Include(x => x.RecurrenceRule)
            .Where(x => x.UserId == current.UserId && !x.IsDeleted && x.IsActive && x.IsRecurrent)
            .ToListAsync(cancellationToken);

        foreach (var expense in expenses)
        {
            foreach (var occurrenceDate in GetExpenseChecklistDates(expense, rangeStart, rangeEnd))
            {
                if (existingItems.Any(x => x.SourceType == "Expense" && x.SourceId == expense.Id && x.DueDate == occurrenceDate)) continue;
                newItems.Add(new ChecklistItem { UserId = current.UserId, SourceType = "Expense", SourceId = expense.Id, DueDate = occurrenceDate, Notes = SerializeChecklistNotes(expense.Concept, expense.Amount, null, null) });
            }
        }

        if (newItems.Count > 0)
        {
            await dbContext.ChecklistItems.AddRangeAsync(newItems, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            existingItems.AddRange(newItems);
        }

        var incomeLookup = incomes.ToDictionary(x => x.Id, x => x);
        var expenseLookup = expenses.ToDictionary(x => x.Id, x => x);

        return existingItems
            .OrderBy(x => x.DueDate)
            .ThenBy(x => x.SourceType)
            .ThenBy(x => x.Notes)
            .Select(x => MapChecklistItem(x, incomeLookup, expenseLookup))
            .ToArray();
    }

    public async Task<ChecklistItemDto> CreateQuickItemAsync(CreateQuickChecklistItemDto request, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var sourceType = string.Equals(request.SourceType, "Income", StringComparison.OrdinalIgnoreCase) ? "Income" : "Expense";
        var concept = string.IsNullOrWhiteSpace(request.Concept) ? "Imprevisto" : request.Concept.Trim();
        var amount = Math.Max(0, request.Amount);
        var notes = string.IsNullOrWhiteSpace(request.Notes) ? "Registro rapido desde checklist" : request.Notes.Trim();

        Guid sourceId;
        if (sourceType == "Income")
        {
            var category = await GetOrCreateUnexpectedIncomeCategoryAsync(current.UserId, cancellationToken);
            var income = new Income
            {
                UserId = current.UserId,
                Type = IncomeType.Eventual,
                IncomeCategoryId = category.Id,
                Concept = concept,
                Description = "Ingreso imprevisto agregado desde checklist.",
                Amount = amount,
                ReceivedAmount = 0,
                ScheduledDate = request.DueDate,
                Status = MovementStatus.Pending,
                IsRecurrent = false,
                Tags = "imprevisto,checklist",
                Notes = notes,
                IncomeCategory = category
            };
            await dbContext.Incomes.AddAsync(income, cancellationToken);
            sourceId = income.Id;
        }
        else
        {
            var category = await GetOrCreateUnexpectedExpenseCategoryAsync(current.UserId, cancellationToken);
            var expense = new Expense
            {
                UserId = current.UserId,
                Type = ExpenseType.Emergency,
                ExpenseCategoryId = category.Id,
                Concept = concept,
                Description = "Egreso imprevisto agregado desde checklist.",
                Amount = amount,
                PaidAmount = 0,
                ScheduledDate = request.DueDate,
                Status = MovementStatus.Pending,
                Priority = ExpensePriority.Medium,
                IsRecurrent = false,
                Tags = "imprevisto,checklist",
                Notes = notes,
                ExpenseCategory = category
            };
            await dbContext.Expenses.AddAsync(expense, cancellationToken);
            sourceId = expense.Id;
        }

        var item = new ChecklistItem
        {
            UserId = current.UserId,
            SourceType = sourceType,
            SourceId = sourceId,
            DueDate = request.DueDate,
            Status = ChecklistStatus.Pending,
            Notes = SerializeChecklistNotes(concept, amount, null, notes)
        };

        await dbContext.ChecklistItems.AddAsync(item, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapChecklistItem(item);
    }

    public async Task<ChecklistItemDto?> UpdateStatusAsync(Guid id, UpdateChecklistStatusDto request, CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var item = await dbContext.ChecklistItems.FirstOrDefaultAsync(x => x.Id == id && x.UserId == current.UserId && !x.IsDeleted, cancellationToken);
        if (item is null) return null;

        var previousStatus = item.Status;
        var notePayload = ParseChecklistNotes(item.Notes);
        item.Status = request.Status;
        item.RescheduledDate = request.RescheduledDate;

        if (request.Amount.HasValue)
        {
            notePayload.Amount = request.Amount.Value;
        }

        if (request.ActualDate.HasValue)
        {
            notePayload.ActualDate = request.ActualDate.Value;
        }

        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            notePayload.Note = request.Notes.Trim();
        }

        Income? income = null;
        Expense? expense = null;

        if (string.Equals(item.SourceType, "Income", StringComparison.OrdinalIgnoreCase))
        {
            income = await incomeRepository.GetByIdAsync(item.SourceId, current.UserId, false, cancellationToken);
            if (income is not null)
            {
                notePayload.Concept = string.IsNullOrWhiteSpace(notePayload.Concept) ? income.Concept : notePayload.Concept;
                if (!notePayload.Amount.HasValue)
                {
                    notePayload.Amount = income.Amount;
                }

                if (request.Status == ChecklistStatus.Done)
                {
                    var effectiveActualDate = request.ActualDate ?? item.DueDate;
                    notePayload.ActualDate = effectiveActualDate;
                    income.ActualDate = effectiveActualDate;
                    income.ReceivedAmount = notePayload.Amount ?? income.Amount;
                    income.Status = income.ReceivedAmount > 0 && income.ReceivedAmount < income.Amount
                        ? MovementStatus.Partial
                        : MovementStatus.Completed;

                    if (request.IsFinalOccurrence)
                    {
                        EndIncomeRecurrence(income, effectiveActualDate);
                        await RemoveFuturePendingChecklistItemsAsync(current.UserId, "Income", income.Id, effectiveActualDate, item.Id, cancellationToken);
                    }
                }
            }
        }
        else if (string.Equals(item.SourceType, "Expense", StringComparison.OrdinalIgnoreCase))
        {
            expense = await dbContext.Expenses
                .Include(x => x.RecurrenceRule)
                .FirstOrDefaultAsync(x => x.Id == item.SourceId && x.UserId == current.UserId && !x.IsDeleted, cancellationToken);
            if (expense is not null)
            {
                notePayload.Concept = string.IsNullOrWhiteSpace(notePayload.Concept) ? expense.Concept : notePayload.Concept;
                if (!notePayload.Amount.HasValue)
                {
                    notePayload.Amount = expense.Amount;
                }

                if (request.Status == ChecklistStatus.Done)
                {
                    var effectiveActualDate = request.ActualDate ?? item.DueDate;
                    notePayload.ActualDate = effectiveActualDate;
                    expense.ActualDate = effectiveActualDate;
                    expense.PaidAmount = notePayload.Amount ?? expense.Amount;
                    expense.Status = expense.PaidAmount > 0 && expense.PaidAmount < expense.Amount
                        ? MovementStatus.Partial
                        : MovementStatus.Completed;

                    if (request.IsFinalOccurrence)
                    {
                        EndExpenseRecurrence(expense, effectiveActualDate);
                        await RemoveFuturePendingChecklistItemsAsync(current.UserId, "Expense", expense.Id, effectiveActualDate, item.Id, cancellationToken);
                    }
                }
            }
        }

        item.Notes = SerializeChecklistNotes(notePayload.Concept ?? item.Notes, notePayload.Amount, notePayload.ActualDate, notePayload.Note);

        await dbContext.ChecklistHistories.AddAsync(new ChecklistHistory
        {
            ChecklistItemId = item.Id,
            PreviousStatus = previousStatus,
            NewStatus = request.Status,
            Notes = request.Notes ?? string.Empty
        }, cancellationToken);

        if (request.Status == ChecklistStatus.Done)
        {
            if (request.IsFinalOccurrence)
            {
                // The recurrence was explicitly closed, so no next pending occurrence should be generated.
            }
            else if (item.SourceType == "Income")
            {
                await EnsureNextIncomeOccurrenceAsync(current.UserId, item, cancellationToken);
            }
            else if (item.SourceType == "Expense")
            {
                await EnsureNextExpenseOccurrenceAsync(current.UserId, item, cancellationToken);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (income is not null || expense is not null)
        {
            var incomeLookup = income is null ? new Dictionary<Guid, Income>() : new Dictionary<Guid, Income> { [income.Id] = income };
            var expenseLookup = expense is null ? new Dictionary<Guid, Expense>() : new Dictionary<Guid, Expense> { [expense.Id] = expense };
            return MapChecklistItem(item, incomeLookup, expenseLookup);
        }

        return MapChecklistItem(item);
    }

    private static void EndIncomeRecurrence(Income income, DateOnly finalDate)
    {
        if (!income.IsRecurrent || income.RecurrenceRule is null)
        {
            return;
        }

        income.RecurrenceRule.EndDate = finalDate;
        income.RecurrenceRule.IsActive = false;
        income.RecurrenceRule.IncludeInChecklist = false;
        income.RecurrenceRule.IncludeInCalendar = false;
        income.RecurrenceRule.AutoGeneratePendingOccurrences = false;
        income.IsRecurrent = false;
    }

    private static void EndExpenseRecurrence(Expense expense, DateOnly finalDate)
    {
        if (!expense.IsRecurrent || expense.RecurrenceRule is null)
        {
            return;
        }

        expense.RecurrenceRule.EndDate = finalDate;
        expense.RecurrenceRule.IsActive = false;
        expense.RecurrenceRule.IncludeInChecklist = false;
        expense.RecurrenceRule.IncludeInCalendar = false;
        expense.RecurrenceRule.AutoGeneratePendingOccurrences = false;
        expense.IsRecurrent = false;
    }

    private async Task RemoveFuturePendingChecklistItemsAsync(Guid userId, string sourceType, Guid sourceId, DateOnly finalDate, Guid currentChecklistItemId, CancellationToken cancellationToken)
    {
        var futureItems = await dbContext.ChecklistItems
            .Where(x => x.UserId == userId
                && x.Id != currentChecklistItemId
                && !x.IsDeleted
                && x.SourceType == sourceType
                && x.SourceId == sourceId
                && x.DueDate > finalDate
                && x.Status != ChecklistStatus.Done)
            .ToListAsync(cancellationToken);

        foreach (var futureItem in futureItems)
        {
            futureItem.IsDeleted = true;
            futureItem.IsActive = false;
        }
    }

    private async Task<IncomeCategory> GetOrCreateUnexpectedIncomeCategoryAsync(Guid userId, CancellationToken cancellationToken)
    {
        var category = await dbContext.IncomeCategories
            .FirstOrDefaultAsync(x => !x.IsDeleted && (x.OwnerUserId == userId || x.OwnerUserId == null) && x.Name == "Imprevisto", cancellationToken);

        if (category is not null)
        {
            return category;
        }

        category = new IncomeCategory
        {
            OwnerUserId = userId,
            Name = "Imprevisto",
            Description = "Ingresos imprevistos registrados rapidamente.",
            Color = "#22c55e",
            Icon = "plus",
            DisplayOrder = 999
        };
        await dbContext.IncomeCategories.AddAsync(category, cancellationToken);
        return category;
    }

    private async Task<ExpenseCategory> GetOrCreateUnexpectedExpenseCategoryAsync(Guid userId, CancellationToken cancellationToken)
    {
        var category = await dbContext.ExpenseCategories
            .FirstOrDefaultAsync(x => !x.IsDeleted && (x.OwnerUserId == userId || x.OwnerUserId == null) && x.Name == "Imprevisto", cancellationToken);

        if (category is not null)
        {
            return category;
        }

        category = new ExpenseCategory
        {
            OwnerUserId = userId,
            Name = "Imprevisto",
            Description = "Egresos imprevistos registrados rapidamente.",
            Color = "#ef4444",
            Icon = "alert",
            DisplayOrder = 999
        };
        await dbContext.ExpenseCategories.AddAsync(category, cancellationToken);
        return category;
    }

    private async Task EnsureNextIncomeOccurrenceAsync(Guid userId, ChecklistItem item, CancellationToken cancellationToken)
    {
        var income = await incomeRepository.GetByIdAsync(item.SourceId, userId, false, cancellationToken);
        if (income is null || !income.IsRecurrent || income.RecurrenceRule is null || !income.RecurrenceRule.IsActive || !income.RecurrenceRule.IncludeInChecklist)
        {
            return;
        }

        var nextDueDate = RecurrenceProjection.NextOccurrenceAfter(income, item.DueDate);
        if (!nextDueDate.HasValue)
        {
            return;
        }

        var alreadyExists = await dbContext.ChecklistItems.AnyAsync(x => x.UserId == userId && !x.IsDeleted && x.SourceType == "Income" && x.SourceId == income.Id && x.DueDate == nextDueDate.Value, cancellationToken);
        if (alreadyExists)
        {
            return;
        }

        await dbContext.ChecklistItems.AddAsync(new ChecklistItem
        {
            UserId = userId,
            SourceType = "Income",
            SourceId = income.Id,
            DueDate = nextDueDate.Value,
            Status = ChecklistStatus.Pending,
            Notes = SerializeChecklistNotes(income.Concept, income.Amount, null, null)
        }, cancellationToken);
    }

    private async Task EnsureNextExpenseOccurrenceAsync(Guid userId, ChecklistItem item, CancellationToken cancellationToken)
    {
        var expense = await dbContext.Expenses.Include(x => x.RecurrenceRule).FirstOrDefaultAsync(x => x.Id == item.SourceId && x.UserId == userId && !x.IsDeleted, cancellationToken);
        if (expense is null || !expense.IsRecurrent || expense.RecurrenceRule is null || !expense.RecurrenceRule.IsActive || !expense.RecurrenceRule.IncludeInChecklist)
        {
            return;
        }

        var nextDueDate = NextExpenseOccurrenceAfter(expense, item.DueDate);
        if (!nextDueDate.HasValue)
        {
            return;
        }

        var alreadyExists = await dbContext.ChecklistItems.AnyAsync(x => x.UserId == userId && !x.IsDeleted && x.SourceType == "Expense" && x.SourceId == expense.Id && x.DueDate == nextDueDate.Value, cancellationToken);
        if (alreadyExists)
        {
            return;
        }

        await dbContext.ChecklistItems.AddAsync(new ChecklistItem
        {
            UserId = userId,
            SourceType = "Expense",
            SourceId = expense.Id,
            DueDate = nextDueDate.Value,
            Status = ChecklistStatus.Pending,
            Notes = SerializeChecklistNotes(expense.Concept, expense.Amount, null, null)
        }, cancellationToken);
    }

    private static DateOnly GetEffectiveExpenseStart(Expense expense)
    {
        var createdDate = DateOnly.FromDateTime(expense.CreatedAt == default ? DateTime.UtcNow : expense.CreatedAt);
        var startDate = expense.RecurrenceRule?.StartDate ?? expense.ScheduledDate;
        var effectiveStart = createdDate;

        if (expense.ScheduledDate > effectiveStart)
        {
            effectiveStart = expense.ScheduledDate;
        }

        if (startDate > effectiveStart)
        {
            effectiveStart = startDate;
        }

        return effectiveStart;
    }
    private static IEnumerable<DateOnly> GetExpenseChecklistDates(Expense expense, DateOnly from, DateOnly to)
    {
        if (!expense.IsRecurrent || expense.RecurrenceRule is null || !expense.RecurrenceRule.IsActive || !expense.RecurrenceRule.IncludeInChecklist)
        {
            yield break;
        }

        var rule = expense.RecurrenceRule;
        var current = GetEffectiveExpenseStart(expense);
        var maxDate = rule.EndDate.HasValue && rule.EndDate.Value < to ? rule.EndDate.Value : to;
        if (current > maxDate)
        {
            yield break;
        }

        while (current <= maxDate)
        {
            if (current >= from && MatchesExpenseRule(current, expense))
            {
                yield return current;
            }

            current = NextExpenseDate(current, expense);
            if (current == default)
            {
                yield break;
            }
        }
    }
    private static bool ShouldIncludeExpenseInChecklist(Expense expense, DateOnly targetDate)
    {
        if (!expense.IsRecurrent || expense.RecurrenceRule is null || !expense.RecurrenceRule.IsActive)
        {
            return expense.ScheduledDate == targetDate;
        }

        if (!expense.RecurrenceRule.IncludeInChecklist)
        {
            return false;
        }

        return IsExpenseDueOnDate(expense, targetDate);
    }

    private static bool IsExpenseDueOnDate(Expense expense, DateOnly targetDate)
    {
        var rule = expense.RecurrenceRule!;
        var current = GetEffectiveExpenseStart(expense);
        if (targetDate < current) return false;
        if (rule.EndDate.HasValue && targetDate > rule.EndDate.Value) return false;

        while (current < targetDate)
        {
            current = NextExpenseDate(current, expense);
            if (current == default) return false;
            if (rule.EndDate.HasValue && current > rule.EndDate.Value) return false;
        }

        return current == targetDate && MatchesExpenseRule(current, expense);
    }

    private static DateOnly? NextExpenseOccurrenceAfter(Expense expense, DateOnly currentDate)
    {
        if (!expense.IsRecurrent || expense.RecurrenceRule is null || !expense.RecurrenceRule.IsActive)
        {
            return null;
        }

        var rule = expense.RecurrenceRule;
        var nextDate = NextExpenseDate(currentDate, expense);
        if (nextDate == default) return null;
        if (rule.EndDate.HasValue && nextDate > rule.EndDate.Value) return null;

        while (nextDate != default && !MatchesExpenseRule(nextDate, expense))
        {
            nextDate = NextExpenseDate(nextDate, expense);
            if (nextDate == default) return null;
            if (rule.EndDate.HasValue && nextDate > rule.EndDate.Value) return null;
        }

        return nextDate == default ? null : nextDate;
    }

    private static bool MatchesExpenseRule(DateOnly date, Expense expense)
    {
        var rule = expense.RecurrenceRule!;
        if (rule.Frequency == RecurrenceFrequency.Weekly && !string.IsNullOrWhiteSpace(rule.DaysOfWeek))
        {
            var validDays = rule.DaysOfWeek.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return validDays.Any(x => string.Equals(x, date.DayOfWeek.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        if (rule.Frequency == RecurrenceFrequency.Monthly)
        {
            if (string.Equals(rule.ExecutionRule, "LastDayOfMonth", StringComparison.OrdinalIgnoreCase))
            {
                return date.Day == DateTime.DaysInMonth(date.Year, date.Month);
            }

            if (rule.DayOfMonth.HasValue)
            {
                return date.Day == rule.DayOfMonth.Value;
            }
        }

        return true;
    }

    private static DateOnly NextExpenseDate(DateOnly current, Expense expense)
    {
        var rule = expense.RecurrenceRule!;
        var interval = Math.Max(1, rule.Interval);
        return rule.Frequency switch
        {
            RecurrenceFrequency.Daily => current.AddDays(interval),
            RecurrenceFrequency.Weekly => current.AddDays(7 * interval),
            RecurrenceFrequency.BiWeekly => current.AddDays(14 * interval),
            RecurrenceFrequency.Monthly => NextExpenseMonthlyDate(current, interval, rule),
            RecurrenceFrequency.Yearly => current.AddYears(interval),
            RecurrenceFrequency.Custom when string.Equals(rule.CustomIntervalUnit, "Weeks", StringComparison.OrdinalIgnoreCase) => current.AddDays(7 * interval),
            RecurrenceFrequency.Custom when string.Equals(rule.CustomIntervalUnit, "Months", StringComparison.OrdinalIgnoreCase) => NextExpenseMonthlyDate(current, interval, rule),
            RecurrenceFrequency.Custom => current.AddDays(interval),
            _ => default
        };
    }

    private static DateOnly NextExpenseMonthlyDate(DateOnly current, int interval, RecurrenceRule rule)
    {
        var nextBase = current.AddMonths(interval);
        if (string.Equals(rule.ExecutionRule, "LastDayOfMonth", StringComparison.OrdinalIgnoreCase))
        {
            var lastDay = DateTime.DaysInMonth(nextBase.Year, nextBase.Month);
            return new DateOnly(nextBase.Year, nextBase.Month, lastDay);
        }

        if (rule.DayOfMonth.HasValue)
        {
            var safeDay = Math.Min(rule.DayOfMonth.Value, DateTime.DaysInMonth(nextBase.Year, nextBase.Month));
            return new DateOnly(nextBase.Year, nextBase.Month, safeDay);
        }

        return nextBase;
    }

    private static ChecklistItemDto MapChecklistItem(ChecklistItem item)
    {
        var notePayload = ParseChecklistNotes(item.Notes);
        return new ChecklistItemDto
        {
            Id = item.Id,
            SourceType = item.SourceType,
            SourceId = item.SourceId,
            DueDate = item.DueDate,
            ActualDate = notePayload.ActualDate,
            Status = item.Status,
            Notes = notePayload.Note ?? string.Empty,
            Concept = notePayload.Concept ?? item.Notes,
            Amount = notePayload.Amount ?? 0m
        };
    }

    private static ChecklistItemDto MapChecklistItem(ChecklistItem item, IReadOnlyDictionary<Guid, Income> incomeLookup, IReadOnlyDictionary<Guid, Expense> expenseLookup)
    {
        var notePayload = ParseChecklistNotes(item.Notes);
        var concept = notePayload.Concept;
        var amount = notePayload.Amount;

        if (string.Equals(item.SourceType, "Income", StringComparison.OrdinalIgnoreCase) && incomeLookup.TryGetValue(item.SourceId, out var income))
        {
            concept ??= string.IsNullOrWhiteSpace(income.Concept) ? null : income.Concept;
            amount ??= income.Amount;
        }
        else if (string.Equals(item.SourceType, "Expense", StringComparison.OrdinalIgnoreCase) && expenseLookup.TryGetValue(item.SourceId, out var expense))
        {
            concept ??= string.IsNullOrWhiteSpace(expense.Concept) ? null : expense.Concept;
            amount ??= expense.Amount;
        }

        return new ChecklistItemDto
        {
            Id = item.Id,
            SourceType = item.SourceType,
            SourceId = item.SourceId,
            DueDate = item.DueDate,
            ActualDate = notePayload.ActualDate,
            Status = item.Status,
            Notes = notePayload.Note ?? string.Empty,
            Concept = concept ?? item.Notes,
            Amount = amount ?? 0m
        };
    }

    private static ChecklistNotePayload ParseChecklistNotes(string notes)
    {
        if (string.IsNullOrWhiteSpace(notes))
        {
            return new ChecklistNotePayload();
        }

        var trimmed = notes.Trim();
        if (trimmed.StartsWith("{"))
        {
            try
            {
                var payload = JsonSerializer.Deserialize<ChecklistNotePayload>(trimmed);
                if (payload is not null)
                {
                    return payload;
                }
            }
            catch
            {
            }
        }

        return new ChecklistNotePayload { Concept = trimmed };
    }

    private static string SerializeChecklistNotes(string concept, decimal? amount, DateOnly? actualDate, string? note)
    {
        return JsonSerializer.Serialize(new ChecklistNotePayload
        {
            Concept = string.IsNullOrWhiteSpace(concept) ? "Movimiento financiero" : concept.Trim(),
            Amount = amount,
            ActualDate = actualDate,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        });
    }

    private sealed class ChecklistNotePayload
    {
        public string? Concept { get; set; }
        public decimal? Amount { get; set; }
        public DateOnly? ActualDate { get; set; }
        public string? Note { get; set; }
    }
}

public sealed class SettingsService(FinancesDbContext dbContext, ICurrentUserService currentUserService) : ISettingsService
{
    public async Task<UserSettingDto> GetUserSettingsAsync(CancellationToken cancellationToken = default)
    {
        var current = currentUserService.GetCurrentUser();
        var settings = await dbContext.UserSettings.FirstOrDefaultAsync(x => x.UserId == current.UserId && !x.IsDeleted, cancellationToken);
        if (settings is null)
        {
            settings = new UserSetting { UserId = current.UserId, DashboardLayout = "executive-grid", PreferredPeriod = "month", CutoffDay = 1, ShowChecklistOnHome = true, ShowNotifications = true };
            await dbContext.UserSettings.AddAsync(settings, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return new UserSettingDto { DashboardLayout = settings.DashboardLayout, PreferredPeriod = settings.PreferredPeriod, CutoffDay = settings.CutoffDay, ShowChecklistOnHome = settings.ShowChecklistOnHome, ShowNotifications = settings.ShowNotifications };
    }
}

internal static class RecurrenceProjection
{
    internal sealed class IncomeOccurrence
    {
        public Guid SourceId { get; init; }
        public string Concept { get; init; } = string.Empty;
        public string CategoryName { get; init; } = string.Empty;
        public decimal Amount { get; init; }
        public DateOnly Date { get; init; }
        public MovementStatus Status { get; init; }
        public bool IncludeInCalendar { get; init; }
        public bool IncludeInChecklist { get; init; }
        public string Color { get; init; } = "#16a34a";
    }

    public static IEnumerable<IncomeOccurrence> Expand(IEnumerable<Income> incomes, DateOnly from, DateOnly to)
    {
        foreach (var income in incomes)
        {
            if (!income.IsRecurrent || income.RecurrenceRule is null || !income.RecurrenceRule.IsActive)
            {
                if (income.ScheduledDate >= from && income.ScheduledDate <= to)
                {
                    yield return BuildOccurrence(income, income.ScheduledDate);
                }
                continue;
            }

            foreach (var occurrence in GenerateRecurringDates(income, from, to))
            {
                yield return BuildOccurrence(income, occurrence);
            }
        }
    }

    public static DateOnly? NextOccurrenceAfter(Income income, DateOnly currentDate)
    {
        if (!income.IsRecurrent || income.RecurrenceRule is null || !income.RecurrenceRule.IsActive)
        {
            return null;
        }

        var rule = income.RecurrenceRule;
        var nextDate = NextDate(currentDate, income);
        if (nextDate == default)
        {
            return null;
        }

        if (rule.EndDate.HasValue && nextDate > rule.EndDate.Value)
        {
            return null;
        }

        while (nextDate != default && !MatchesRule(nextDate, income))
        {
            nextDate = NextDate(nextDate, income);
            if (nextDate == default)
            {
                return null;
            }

            if (rule.EndDate.HasValue && nextDate > rule.EndDate.Value)
            {
                return null;
            }
        }

        return nextDate == default ? null : nextDate;
    }

    private static IncomeOccurrence BuildOccurrence(Income income, DateOnly date) => new()
    {
        SourceId = income.Id,
        Concept = income.Concept,
        CategoryName = income.IncomeCategory.Name,
        Amount = income.Amount,
        Date = date,
        Status = income.Status,
        IncludeInCalendar = income.RecurrenceRule?.IncludeInCalendar ?? true,
        IncludeInChecklist = income.RecurrenceRule?.IncludeInChecklist ?? false,
        Color = income.IncomeCategory.Color ?? "#16a34a"
    };

    private static DateOnly GetEffectiveIncomeStart(Income income)
    {
        var createdDate = DateOnly.FromDateTime(income.CreatedAt == default ? DateTime.UtcNow : income.CreatedAt);
        var startDate = income.RecurrenceRule?.StartDate ?? income.ScheduledDate;
        return MaxDate(createdDate, income.ScheduledDate, startDate);
    }

    private static DateOnly MaxDate(params DateOnly[] dates)
    {
        var max = dates[0];
        for (var i = 1; i < dates.Length; i++)
        {
            if (dates[i] > max)
            {
                max = dates[i];
            }
        }

        return max;
    }
    private static IEnumerable<DateOnly> GenerateRecurringDates(Income income, DateOnly from, DateOnly to)
    {
        var rule = income.RecurrenceRule!;
        var current = GetEffectiveIncomeStart(income);
        var maxDate = rule.EndDate.HasValue && rule.EndDate.Value < to ? rule.EndDate.Value : to;
        if (current > maxDate) yield break;

        while (current <= maxDate)
        {
            if (current >= from && MatchesRule(current, income)) yield return current;
            current = NextDate(current, income);
            if (current == default) yield break;
        }
    }

    private static bool MatchesRule(DateOnly date, Income income)
    {
        var rule = income.RecurrenceRule!;
        if (rule.Frequency == RecurrenceFrequency.Weekly && !string.IsNullOrWhiteSpace(rule.DaysOfWeek))
        {
            var validDays = rule.DaysOfWeek.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return validDays.Any(x => string.Equals(x, date.DayOfWeek.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        if (rule.Frequency == RecurrenceFrequency.Monthly)
        {
            if (string.Equals(rule.ExecutionRule, "LastDayOfMonth", StringComparison.OrdinalIgnoreCase))
            {
                return date.Day == DateTime.DaysInMonth(date.Year, date.Month);
            }

            if (rule.DayOfMonth.HasValue)
            {
                return date.Day == rule.DayOfMonth.Value;
            }
        }

        return true;
    }

    private static DateOnly NextDate(DateOnly current, Income income)
    {
        var rule = income.RecurrenceRule!;
        var interval = Math.Max(1, rule.Interval);
        return rule.Frequency switch
        {
            RecurrenceFrequency.Daily => current.AddDays(interval),
            RecurrenceFrequency.Weekly => current.AddDays(7 * interval),
            RecurrenceFrequency.BiWeekly => current.AddDays(14 * interval),
            RecurrenceFrequency.Monthly => NextMonthlyDate(current, interval, rule),
            RecurrenceFrequency.Yearly => current.AddYears(interval),
            RecurrenceFrequency.Custom when string.Equals(rule.CustomIntervalUnit, "Weeks", StringComparison.OrdinalIgnoreCase) => current.AddDays(7 * interval),
            RecurrenceFrequency.Custom when string.Equals(rule.CustomIntervalUnit, "Months", StringComparison.OrdinalIgnoreCase) => NextMonthlyDate(current, interval, rule),
            RecurrenceFrequency.Custom => current.AddDays(interval),
            _ => default
        };
    }

    private static DateOnly NextMonthlyDate(DateOnly current, int interval, RecurrenceRule rule)
    {
        var nextBase = current.AddMonths(interval);
        if (string.Equals(rule.ExecutionRule, "LastDayOfMonth", StringComparison.OrdinalIgnoreCase))
        {
            var lastDay = DateTime.DaysInMonth(nextBase.Year, nextBase.Month);
            return new DateOnly(nextBase.Year, nextBase.Month, lastDay);
        }

        if (rule.DayOfMonth.HasValue)
        {
            var safeDay = Math.Min(rule.DayOfMonth.Value, DateTime.DaysInMonth(nextBase.Year, nextBase.Month));
            return new DateOnly(nextBase.Year, nextBase.Month, safeDay);
        }

        return nextBase;
    }
}




















