using Finances.Domain.Common;
using Finances.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finances.Infrastructure.Persistence;

public sealed class FinancesDbContext(DbContextOptions<FinancesDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<IncomeCategory> IncomeCategories => Set<IncomeCategory>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<ExpenseSubcategory> ExpenseSubcategories => Set<ExpenseSubcategory>();
    public DbSet<Income> Incomes => Set<Income>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<IncomeMethod> IncomeMethods => Set<IncomeMethod>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<FinancialAccount> FinancialAccounts => Set<FinancialAccount>();
    public DbSet<RecurrenceRule> RecurrenceRules => Set<RecurrenceRule>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<ChecklistHistory> ChecklistHistories => Set<ChecklistHistory>();
    public DbSet<UserSetting> UserSettings => Set<UserSetting>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<DashboardWidget> DashboardWidgets => Set<DashboardWidget>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<User>().HasOne(x => x.PrimaryUser).WithMany(x => x.AssociatedUsers).HasForeignKey(x => x.PrimaryUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserRole>().HasKey(x => new { x.UserId, x.RoleId });
        modelBuilder.Entity<UserPermission>().HasKey(x => new { x.UserId, x.PermissionId });
        modelBuilder.Entity<IncomeCategory>().HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
        modelBuilder.Entity<ExpenseCategory>().HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
        modelBuilder.Entity<ExpenseSubcategory>().HasIndex(x => new { x.ExpenseCategoryId, x.Name }).IsUnique();
        modelBuilder.Entity<FinancialAccount>().HasOne<User>().WithMany(x => x.FinancialAccounts).HasForeignKey(x => x.UserId);
        modelBuilder.Entity<RecurrenceRule>().Property(x => x.Interval).HasColumnName("IntervalValue");
        modelBuilder.Entity<Income>().HasOne(x => x.User).WithMany(x => x.Incomes).HasForeignKey(x => x.UserId);
        modelBuilder.Entity<Income>().HasOne(x => x.IncomeCategory).WithMany(x => x.Incomes).HasForeignKey(x => x.IncomeCategoryId);
        modelBuilder.Entity<Income>().HasOne(x => x.RecurrenceRule).WithMany().HasForeignKey(x => x.RecurrenceRuleId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Income>().HasOne(x => x.IncomeMethod).WithMany().HasForeignKey(x => x.IncomeMethodId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Income>().HasOne(x => x.FinancialAccount).WithMany().HasForeignKey(x => x.FinancialAccountId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Expense>().HasOne(x => x.User).WithMany(x => x.Expenses).HasForeignKey(x => x.UserId);
        modelBuilder.Entity<Expense>().HasOne(x => x.ExpenseCategory).WithMany(x => x.Expenses).HasForeignKey(x => x.ExpenseCategoryId);
        modelBuilder.Entity<Expense>().HasOne(x => x.ExpenseSubcategory).WithMany().HasForeignKey(x => x.ExpenseSubcategoryId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Expense>().HasOne(x => x.RecurrenceRule).WithMany().HasForeignKey(x => x.RecurrenceRuleId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Expense>().HasOne(x => x.PaymentMethod).WithMany().HasForeignKey(x => x.PaymentMethodId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Expense>().HasOne(x => x.FinancialAccount).WithMany().HasForeignKey(x => x.FinancialAccountId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<ChecklistHistory>().ToTable("ChecklistHistory");
        modelBuilder.Entity<ChecklistHistory>().HasOne(x => x.ChecklistItem).WithMany(x => x.History).HasForeignKey(x => x.ChecklistItemId);

        var adminRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var primaryRoleId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var associatedRoleId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        modelBuilder.Entity<Role>().HasData(
            new Role { Id = adminRoleId, Name = "Administrator", Description = "Global administrator" },
            new Role { Id = primaryRoleId, Name = "PrimaryUser", Description = "Primary household owner" },
            new Role { Id = associatedRoleId, Name = "AssociatedUser", Description = "Associated household user" }
        );

        modelBuilder.Entity<IncomeMethod>().HasData(
            new IncomeMethod { Id = Guid.Parse("44444444-4444-4444-4444-444444444441"), Name = "Transferencia", Description = "Ingreso por transferencia" },
            new IncomeMethod { Id = Guid.Parse("44444444-4444-4444-4444-444444444442"), Name = "Efectivo", Description = "Ingreso en efectivo" },
            new IncomeMethod { Id = Guid.Parse("44444444-4444-4444-4444-444444444443"), Name = "Nomina", Description = "Abono de nomina" },
            new IncomeMethod { Id = Guid.Parse("44444444-4444-4444-4444-444444444444"), Name = "Plataforma", Description = "Ingreso desde plataforma o pasarela" }
        );

        modelBuilder.Entity<PaymentMethod>().HasData(
            new PaymentMethod { Id = Guid.Parse("55555555-5555-5555-5555-555555555551"), Name = "Tarjeta", Description = "Pago con tarjeta" },
            new PaymentMethod { Id = Guid.Parse("55555555-5555-5555-5555-555555555552"), Name = "Transferencia", Description = "Pago por transferencia" }
        );

        modelBuilder.Entity<IncomeCategory>().HasData(
            new IncomeCategory { Id = Guid.Parse("66666666-6666-6666-6666-666666666661"), Name = "Salario", Description = "Ingresos laborales", Color = "#16a34a", DisplayOrder = 1 },
            new IncomeCategory { Id = Guid.Parse("66666666-6666-6666-6666-666666666662"), Name = "Freelance", Description = "Ingresos por servicios", Color = "#2563eb", DisplayOrder = 2 }
        );

        modelBuilder.Entity<ExpenseCategory>().HasData(
            new ExpenseCategory { Id = Guid.Parse("77777777-7777-7777-7777-777777777771"), Name = "Hogar", Description = "Gastos del hogar", Color = "#f97316", DisplayOrder = 1 },
            new ExpenseCategory { Id = Guid.Parse("77777777-7777-7777-7777-777777777772"), Name = "Transporte", Description = "Movilidad", Color = "#8b5cf6", DisplayOrder = 2 }
        );
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}



