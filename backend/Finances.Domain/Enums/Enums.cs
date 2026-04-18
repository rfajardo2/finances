namespace Finances.Domain.Enums;

public enum UserStatus { Pending = 1, Active = 2, Inactive = 3, Locked = 4 }
public enum UserRoleType { Administrator = 1, PrimaryUser = 2, AssociatedUser = 3 }
public enum IncomeType { Recurrent = 1, Casual = 2, Eventual = 3 }
public enum ExpenseType { Recurrent = 1, Casual = 2, Eventual = 3, Emergency = 4 }
public enum MovementStatus { Pending = 1, Completed = 2, Partial = 3, Cancelled = 4, Overdue = 5 }
public enum ExpensePriority { Low = 1, Medium = 2, High = 3, Critical = 4 }
public enum RecurrenceFrequency { None = 0, Daily = 1, Weekly = 2, BiWeekly = 3, Monthly = 4, Quarterly = 5, Yearly = 6, Custom = 7 }
public enum ChecklistStatus { Pending = 1, Done = 2, Partial = 3, NotDone = 4, Rescheduled = 5 }
