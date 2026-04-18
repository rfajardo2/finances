using Finances.Application.Interfaces.Repositories;
using Finances.Domain.Entities;
using Finances.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Finances.Infrastructure.Repositories;

public sealed class UserRepository(FinancesDbContext dbContext) : IUserRepository
{
    public async Task AddAsync(User user, CancellationToken cancellationToken = default) => await dbContext.Users.AddAsync(user, cancellationToken);
    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) => dbContext.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role).FirstOrDefaultAsync(x => x.Email == email && !x.IsDeleted, cancellationToken);
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => dbContext.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role).FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
    public async Task<IReadOnlyCollection<User>> GetAccessibleUsersAsync(Guid currentUserId, bool isAdmin, CancellationToken cancellationToken = default) => isAdmin
        ? await dbContext.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role).Where(x => !x.IsDeleted).ToListAsync(cancellationToken)
        : await dbContext.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role).Where(x => !x.IsDeleted && (x.Id == currentUserId || x.PrimaryUserId == currentUserId)).ToListAsync(cancellationToken);
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}

public sealed class CategoryRepository(FinancesDbContext dbContext) : ICategoryRepository
{
    public async Task<IReadOnlyCollection<IncomeCategory>> GetIncomeCategoriesAsync(Guid userId, bool isAdmin, CancellationToken cancellationToken = default) => await dbContext.IncomeCategories.Where(x => !x.IsDeleted && (x.OwnerUserId == null || x.OwnerUserId == userId || isAdmin)).OrderBy(x => x.DisplayOrder).ToListAsync(cancellationToken);
    public async Task<IReadOnlyCollection<ExpenseCategory>> GetExpenseCategoriesAsync(Guid userId, bool isAdmin, CancellationToken cancellationToken = default) => await dbContext.ExpenseCategories.Where(x => !x.IsDeleted && (x.OwnerUserId == null || x.OwnerUserId == userId || isAdmin)).OrderBy(x => x.DisplayOrder).ToListAsync(cancellationToken);
    public Task<IncomeCategory?> GetIncomeCategoryAsync(Guid id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default) => dbContext.IncomeCategories.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && (x.OwnerUserId == null || x.OwnerUserId == userId || isAdmin), cancellationToken);
    public Task<ExpenseCategory?> GetExpenseCategoryAsync(Guid id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default) => dbContext.ExpenseCategories.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && (x.OwnerUserId == null || x.OwnerUserId == userId || isAdmin), cancellationToken);
    public async Task AddIncomeCategoryAsync(IncomeCategory category, CancellationToken cancellationToken = default) => await dbContext.IncomeCategories.AddAsync(category, cancellationToken);
    public async Task AddExpenseCategoryAsync(ExpenseCategory category, CancellationToken cancellationToken = default) => await dbContext.ExpenseCategories.AddAsync(category, cancellationToken);
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}

public sealed class IncomeRepository(FinancesDbContext dbContext) : IIncomeRepository
{
    private IQueryable<Income> Query() => dbContext.Incomes
        .Include(x => x.IncomeCategory)
        .Include(x => x.RecurrenceRule)
        .Include(x => x.IncomeMethod)
        .Include(x => x.FinancialAccount)
        .Where(x => !x.IsDeleted);

    public async Task AddAsync(Income income, CancellationToken cancellationToken = default) => await dbContext.Incomes.AddAsync(income, cancellationToken);
    public Task<Income?> GetByIdAsync(Guid id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default) => Query().FirstOrDefaultAsync(x => x.Id == id && (x.UserId == userId || isAdmin), cancellationToken);
    public async Task<IReadOnlyCollection<Income>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default) => await Query().Where(x => x.UserId == userId).OrderByDescending(x => x.ScheduledDate).ToListAsync(cancellationToken);
    public async Task<IReadOnlyCollection<Income>> GetProjectedByUserAsync(Guid userId, CancellationToken cancellationToken = default) => await Query().Where(x => x.UserId == userId && x.IsActive).ToListAsync(cancellationToken);
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}

public sealed class ExpenseRepository(FinancesDbContext dbContext) : IExpenseRepository
{
    private IQueryable<Expense> Query() => dbContext.Expenses
        .Include(x => x.ExpenseCategory)
        .Include(x => x.ExpenseSubcategory)
        .Include(x => x.RecurrenceRule)
        .Include(x => x.PaymentMethod)
        .Include(x => x.FinancialAccount)
        .Where(x => !x.IsDeleted);

    public async Task AddAsync(Expense expense, CancellationToken cancellationToken = default) => await dbContext.Expenses.AddAsync(expense, cancellationToken);
    public Task<Expense?> GetByIdAsync(Guid id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default) => Query().FirstOrDefaultAsync(x => x.Id == id && (x.UserId == userId || isAdmin), cancellationToken);
    public async Task<IReadOnlyCollection<Expense>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default) => await Query().Where(x => x.UserId == userId).OrderByDescending(x => x.ScheduledDate).ToListAsync(cancellationToken);
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}

