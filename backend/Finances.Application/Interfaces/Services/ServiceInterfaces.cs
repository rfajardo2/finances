using Finances.Domain.Entities;
using Finances.Application.DTOs.Auth;
using Finances.Application.DTOs.Users;
using Finances.Application.DTOs.Categories;
using Finances.Application.DTOs.Incomes;
using Finances.Application.DTOs.Expenses;
using Finances.Application.DTOs.Dashboard;
using Finances.Application.DTOs.Reports;
using Finances.Application.DTOs.Calendar;
using Finances.Application.DTOs.Checklist;
using Finances.Application.DTOs.Settings;
using Finances.Application.Abstractions;

namespace Finances.Application.Interfaces.Services;

public interface ICurrentUserService { CurrentUserContext GetCurrentUser(); }
public interface IPasswordHasher { string Hash(string password); bool Verify(string password, string passwordHash); }
public interface IJwtTokenService { string GenerateAccessToken(User user, IReadOnlyCollection<string> roles); }
public interface IAuthService { Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default); Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default); }
public interface IUserService { Task<IReadOnlyCollection<UserDto>> GetUsersAsync(CancellationToken cancellationToken = default); Task<UserDto?> GetUserAsync(Guid id, CancellationToken cancellationToken = default); Task<UserDto> CreateUserAsync(CreateUserDto request, CancellationToken cancellationToken = default); Task<UserDto?> UpdateUserAsync(Guid id, UpdateUserDto request, CancellationToken cancellationToken = default); Task<bool> DeleteUserAsync(Guid id, CancellationToken cancellationToken = default); }
public interface ICategoryService { Task<IReadOnlyCollection<IncomeCategoryDto>> GetIncomeCategoriesAsync(CancellationToken cancellationToken = default); Task<IReadOnlyCollection<ExpenseCategoryDto>> GetExpenseCategoriesAsync(CancellationToken cancellationToken = default); Task<IncomeCategoryDto> CreateIncomeCategoryAsync(CreateCategoryDto request, CancellationToken cancellationToken = default); Task<ExpenseCategoryDto> CreateExpenseCategoryAsync(CreateCategoryDto request, CancellationToken cancellationToken = default); }
public interface IIncomeService { Task<IReadOnlyCollection<IncomeDto>> GetAsync(CancellationToken cancellationToken = default); Task<IncomeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default); Task<IncomeOptionsDto> GetOptionsAsync(CancellationToken cancellationToken = default); Task<IncomeDto> CreateAsync(CreateIncomeDto request, CancellationToken cancellationToken = default); Task<IncomeDto?> UpdateAsync(Guid id, UpdateIncomeDto request, CancellationToken cancellationToken = default); Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default); }
public interface IExpenseService { Task<IReadOnlyCollection<ExpenseDto>> GetAsync(CancellationToken cancellationToken = default); Task<ExpenseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default); Task<ExpenseOptionsDto> GetOptionsAsync(CancellationToken cancellationToken = default); Task<ExpenseDto> CreateAsync(CreateExpenseDto request, CancellationToken cancellationToken = default); Task<ExpenseDto?> UpdateAsync(Guid id, UpdateExpenseDto request, CancellationToken cancellationToken = default); Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default); }
public interface IDashboardService { Task<DashboardSummaryDto> GetSummaryAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default); }
public interface IReportService { Task<FinancialReportDto> GetFinancialReportAsync(ReportFilterDto filter, CancellationToken cancellationToken = default); }
public interface ICalendarService { Task<IReadOnlyCollection<CalendarEventDto>> GetEventsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default); }
public interface IChecklistService { Task<IReadOnlyCollection<ChecklistItemDto>> GetPendingAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default); Task<ChecklistItemDto> CreateQuickItemAsync(CreateQuickChecklistItemDto request, CancellationToken cancellationToken = default); Task<ChecklistItemDto?> UpdateStatusAsync(Guid id, UpdateChecklistStatusDto request, CancellationToken cancellationToken = default); }
public interface ISettingsService { Task<UserSettingDto> GetUserSettingsAsync(CancellationToken cancellationToken = default); }



