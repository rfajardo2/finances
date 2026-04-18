using Finances.Domain.Common;
using Finances.Domain.Enums;

namespace Finances.Domain.Entities;

public sealed class Role : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

public sealed class Permission : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ICollection<UserPermission> UserPermissions { get; set; } = new List<UserPermission>();
}

public sealed class User : AuditableEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string PreferredCurrency { get; set; } = "COP";
    public string TimeZone { get; set; } = "America/Bogota";
    public UserStatus Status { get; set; } = UserStatus.Active;
    public Guid? PrimaryUserId { get; set; }
    public User? PrimaryUser { get; set; }
    public ICollection<User> AssociatedUsers { get; set; } = new List<User>();
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<UserPermission> UserPermissions { get; set; } = new List<UserPermission>();
    public ICollection<Income> Incomes { get; set; } = new List<Income>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
    public ICollection<FinancialAccount> FinancialAccounts { get; set; } = new List<FinancialAccount>();
}

public sealed class UserRole
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public User User { get; set; } = default!;
    public Role Role { get; set; } = default!;
}

public sealed class UserPermission
{
    public Guid UserId { get; set; }
    public Guid PermissionId { get; set; }
    public User User { get; set; } = default!;
    public Permission Permission { get; set; } = default!;
}

public sealed class IncomeCategory : AuditableEntity
{
    public Guid? OwnerUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Color { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public ICollection<Income> Incomes { get; set; } = new List<Income>();
}

public sealed class ExpenseCategory : AuditableEntity
{
    public Guid? OwnerUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Color { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public ICollection<ExpenseSubcategory> Subcategories { get; set; } = new List<ExpenseSubcategory>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}

public sealed class ExpenseSubcategory : AuditableEntity
{
    public Guid ExpenseCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public ExpenseCategory ExpenseCategory { get; set; } = default!;
}

public sealed class FinancialAccount : UserOwnedEntity
{
    public string Name { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public decimal CurrentBalance { get; set; }
    public string CurrencyCode { get; set; } = "COP";
}

public sealed class IncomeMethod : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class PaymentMethod : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class RecurrenceRule : AuditableEntity
{
    public Guid UserId { get; set; }
    public string SourceType { get; set; } = "Income";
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
    public DateTime? LastGeneratedAt { get; set; }
}

public sealed class Income : UserOwnedEntity
{
    public IncomeType Type { get; set; }
    public Guid IncomeCategoryId { get; set; }
    public Guid? RecurrenceRuleId { get; set; }
    public Guid? IncomeMethodId { get; set; }
    public Guid? FinancialAccountId { get; set; }
    public string Concept { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal ReceivedAmount { get; set; }
    public DateOnly ScheduledDate { get; set; }
    public DateOnly? ActualDate { get; set; }
    public MovementStatus Status { get; set; } = MovementStatus.Pending;
    public bool IsRecurrent { get; set; }
    public string Tags { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public User User { get; set; } = default!;
    public IncomeCategory IncomeCategory { get; set; } = default!;
    public RecurrenceRule? RecurrenceRule { get; set; }
    public IncomeMethod? IncomeMethod { get; set; }
    public FinancialAccount? FinancialAccount { get; set; }
}

public sealed class Expense : UserOwnedEntity
{
    public ExpenseType Type { get; set; }
    public Guid ExpenseCategoryId { get; set; }
    public Guid? ExpenseSubcategoryId { get; set; }
    public Guid? RecurrenceRuleId { get; set; }
    public Guid? PaymentMethodId { get; set; }
    public Guid? FinancialAccountId { get; set; }
    public string Concept { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateOnly ScheduledDate { get; set; }
    public DateOnly? ActualDate { get; set; }
    public MovementStatus Status { get; set; } = MovementStatus.Pending;
    public ExpensePriority Priority { get; set; } = ExpensePriority.Medium;
    public bool IsRecurrent { get; set; }
    public string Tags { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public User User { get; set; } = default!;
    public ExpenseCategory ExpenseCategory { get; set; } = default!;
    public ExpenseSubcategory? ExpenseSubcategory { get; set; }
    public RecurrenceRule? RecurrenceRule { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public FinancialAccount? FinancialAccount { get; set; }
}

public sealed class Budget : UserOwnedEntity
{
    public Guid ExpenseCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
}

public sealed class SavingsGoal : UserOwnedEntity
{
    public string Name { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }
    public decimal CurrentAmount { get; set; }
    public DateOnly? TargetDate { get; set; }
}

public sealed class Notification : UserOwnedEntity
{
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
}

public sealed class ChecklistItem : UserOwnedEntity
{
    public string SourceType { get; set; } = string.Empty;
    public Guid SourceId { get; set; }
    public DateOnly DueDate { get; set; }
    public ChecklistStatus Status { get; set; } = ChecklistStatus.Pending;
    public string Notes { get; set; } = string.Empty;
    public DateOnly? RescheduledDate { get; set; }
    public ICollection<ChecklistHistory> History { get; set; } = new List<ChecklistHistory>();
}

public sealed class ChecklistHistory : AuditableEntity
{
    public Guid ChecklistItemId { get; set; }
    public ChecklistStatus PreviousStatus { get; set; }
    public ChecklistStatus NewStatus { get; set; }
    public string Notes { get; set; } = string.Empty;
    public ChecklistItem ChecklistItem { get; set; } = default!;
}

public sealed class UserSetting : UserOwnedEntity
{
    public string DashboardLayout { get; set; } = string.Empty;
    public string PreferredPeriod { get; set; } = "month";
    public short CutoffDay { get; set; } = 1;
    public bool ShowChecklistOnHome { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
}

public sealed class SystemSetting : AuditableEntity
{
    public string SettingKey { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class DashboardWidget : UserOwnedEntity
{
    public string WidgetCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsVisible { get; set; } = true;
}

public sealed class AuditLog : AuditableEntity
{
    public Guid? UserId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string RecordId { get; set; } = string.Empty;
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
}


