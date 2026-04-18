using Finances.Domain.Entities;

namespace Finances.Application.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<User>> GetAccessibleUsersAsync(Guid currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IIncomeRepository
{
    Task<IReadOnlyCollection<Income>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Income>> GetProjectedByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Income?> GetByIdAsync(Guid id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task AddAsync(Income income, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IExpenseRepository
{
    Task<IReadOnlyCollection<Expense>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Expense?> GetByIdAsync(Guid id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task AddAsync(Expense expense, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICategoryRepository
{
    Task<IReadOnlyCollection<IncomeCategory>> GetIncomeCategoriesAsync(Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ExpenseCategory>> GetExpenseCategoriesAsync(Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<IncomeCategory?> GetIncomeCategoryAsync(Guid id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ExpenseCategory?> GetExpenseCategoryAsync(Guid id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task AddIncomeCategoryAsync(IncomeCategory category, CancellationToken cancellationToken = default);
    Task AddExpenseCategoryAsync(ExpenseCategory category, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

